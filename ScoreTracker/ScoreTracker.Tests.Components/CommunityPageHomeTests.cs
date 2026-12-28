using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.CommunityMap;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityPageHomeTests : CommunityPageTestBase
{
    private const string UnitedStates = Places.UnitedStates;
    private const string AsksForACountry = "You’re not on the map yet. Pick your country, and your light comes on.";
    private const string AsksForAState = "Where in the United States? Pick your state, and your light goes on there.";

    private readonly Dictionary<string, string> _settings = [];

    public CommunityPageHomeTests()
    {
        UiSettings.Setup(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync((string key, CancellationToken _, Guid? _) => _settings.GetValueOrDefault(key));
        UiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback((string key, string value, CancellationToken _) => _settings[key] = value).Returns(Task.CompletedTask);
        var others = new[] { Player("PlayerOne", 17_000, country: UnitedStates, state: "OR"), Player("PlayerTwo", 16_000, country: "Spain") };
        Community(Crew, members: others);
        Community(UnitedStates, members: others[0]);
        Community("Oregon", members: others[0]);
        Community("Spain", members: others[1]);
        Community("Europe", members: others[1]);
    }

    private static string? Asked(IRenderedFragment page) => page.FindAll(".piu-askbar p").SingleOrDefault()?.TextContent;

    [Theory]
    [InlineData(true, null, null, Crew, AsksForACountry, "/Communities?set=Country")]
    [InlineData(false, null, null, Crew, AsksForACountry, "/Communities?set=Country")]
    [InlineData(true, null, null, "Spain", AsksForACountry, "/Communities?set=Country")]
    [InlineData(true, null, null, "Oregon", AsksForACountry, "/Communities?set=Country")]
    [InlineData(true, UnitedStates, null, UnitedStates, AsksForAState, "/Communities?place=United+States+of+America&set=State")]
    [InlineData(false, UnitedStates, null, "Oregon", AsksForAState, "/Communities?place=United+States+of+America&set=State")]
    [InlineData(true, UnitedStates, null, Crew, null, null)]
    [InlineData(true, UnitedStates, null, "Europe", null, null)]
    [InlineData(true, UnitedStates, "OR", UnitedStates, null, null)]
    [InlineData(true, "Spain", null, Crew, null, null)]
    [InlineData(false, "Spain", null, "Spain", null, null)]
    [Trait("Verifies", "CMAP-015")]
    [Trait("Verifies", "CMAP-016")]
    public async Task WhoeverIsNowhereOnTheMapIsAskedUnderTheNameUntilTheySayNotNow(bool isPublic, string? country, string? state, string community, string? asked, string? way)
    {
        SignIn(Player("NIGHTJAR", isPublic: isPublic, country: country, state: state));

        var page = Open(community);

        Assert.Equal((asked, way), (Asked(page), page.FindAll(".piu-askbar a").SingleOrDefault()?.GetAttribute("href")));
        if (asked == null) return;
        Assert.True(page.Find(".cm-head + .piu-askbar").HasAttribute("data-cm-asks"));

        await page.Find(".piu-askbar [data-not-now]").ClickAsync(new MouseEventArgs());

        Assert.Null(Asked(page));
        Assert.Equal("true", _settings[HomeQuestion.NotNowSettingKey]);
        Assert.Null(Asked(Open(community)));
    }

    [Fact]
    [Trait("Verifies", "CMAP-015")]
    public void AVisitorIsAskedNothing()
    {
        Assert.Null(Asked(Open()));
    }

    [Fact]
    [Trait("Verifies", "CMAP-015")]
    public void AnOldSignInAsksNobodyWhoHasAnswered()
    {
        SignIn(Player("NIGHTJAR"));
        var moved = Who(Me).LivingIn("Spain", null);
        Mediator.Setup(m => m.Send(new GetUserByIdQuery(Me), It.IsAny<CancellationToken>())).ReturnsAsync(moved);

        Assert.Null(Asked(Open()));
    }
}
