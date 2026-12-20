using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class UserLabelTests : ComponentTestBase
{
    private readonly Mock<IUserRepository> _users = new();

    public UserLabelTests()
    {
        _users.Setup(u => u.GetCountryImage(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name country, CancellationToken _) =>
                new Uri($"https://piu.test/flags/{country.ToString().ToLowerInvariant()}.png"));
        Services.AddSingleton(_users.Object);
    }

    private static User MakeUser(string name, string? country, string? gameTag = null) =>
        new(Guid.NewGuid(), Name.From(name), true, gameTag == null ? (Name?)null : Name.From(gameTag),
            new Uri("https://piu.test/a.png"), country == null ? (Name?)null : Name.From(country));

    [Fact]
    public void ReparameterizingFromFlaggedToCountrylessUserDropsTheWashAndDoesNotThrow()
    {
        this.RenderInteractive();
        var cut = RenderComponent<UserLabel>(p => p.Add(x => x.User, MakeUser("KR_PLAYER", "KR")));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".user-label.has-flag")));

        cut.SetParametersAndRender(p => p.Add(x => x.User, MakeUser("NOFLAG", null)));

        cut.WaitForAssertion(() =>
        {
            Assert.Empty(cut.FindAll(".user-label.has-flag"));
            Assert.DoesNotContain("--label-flag", cut.Markup);
            Assert.Contains("NOFLAG", cut.Markup);
        });
    }

    [Fact]
    public void ReparameterizingAcrossCountriesSwapsTheWash()
    {
        this.RenderInteractive();
        var cut = RenderComponent<UserLabel>(p => p.Add(x => x.User, MakeUser("KR_PLAYER", "KR")));
        cut.WaitForAssertion(() =>
            Assert.Contains("--label-flag:url('https://piu.test/flags/kr.png')", cut.Markup));

        cut.SetParametersAndRender(p => p.Add(x => x.User, MakeUser("US_PLAYER", "US")));

        cut.WaitForAssertion(() =>
            Assert.Contains("--label-flag:url('https://piu.test/flags/us.png')", cut.Markup));
    }

    [Fact]
    public void TheCountryRidesTheNameTooltipRatherThanAPictureOfAFlag()
    {
        SetRendererInfo(new RendererInfo("Static", false));
        var cut = RenderComponent<UserLabel>(p =>
            p.Add(x => x.User, MakeUser("KR_PLAYER", "South Korea", "TRICKFEET#1208")));

        cut.WaitForAssertion(() =>
        {
            Assert.Equal("TRICKFEET#1208 · South Korea",
                cut.Find(".user-label-name").GetAttribute("title"));
            Assert.Empty(cut.FindAll("img"));
        });
    }

    [Fact]
    public void AnAccountWithNeitherTagNorCountryCarriesNoTooltipAtAll()
    {
        SetRendererInfo(new RendererInfo("Static", false));
        var cut = RenderComponent<UserLabel>(p => p.Add(x => x.User, MakeUser("PLAIN", null)));

        cut.WaitForAssertion(() => Assert.Null(cut.Find(".user-label-name").GetAttribute("title")));
    }

    [Fact]
    public void TheAvatarIsOptionalAndWearsTheCallersSize()
    {
        this.RenderInteractive();
        var cut = RenderComponent<UserLabel>(p => p.Add(x => x.User, MakeUser("KR_PLAYER", "KR")));
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".user-label-avatar")));

        cut.SetParametersAndRender(p => p
            .Add(x => x.ShowAvatar, true)
            .Add(x => x.AvatarSize, 26));

        cut.WaitForAssertion(() =>
        {
            var avatar = cut.Find(".user-label-avatar");
            Assert.Equal("https://piu.test/a.png", avatar.GetAttribute("src"));
            var style = cut.Find(".user-label").GetAttribute("style");
            Assert.Contains("--label-avatar-size:26px", style);
            Assert.Contains("--label-flag:", style);
        });
    }
}
