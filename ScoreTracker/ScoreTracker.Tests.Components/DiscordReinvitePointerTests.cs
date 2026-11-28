using System;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class DiscordReinvitePointerTests : ComponentTestBase
{
    private const string Invite = "https://discord.com/oauth2/authorize?client_id=1&permissions=268782592";

    private readonly Mock<IUiSettingsAccessor> _settings = new();

    private static readonly Guid CommunityId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private IRenderedComponent<DiscordReinvitePointer> Render(bool show = true) =>
        RenderComponent<DiscordReinvitePointer>(p => p
            .Add(c => c.Show, show)
            .Add(c => c.InviteUrl, Invite)
            .Add(c => c.CommunityId, CommunityId));

    public DiscordReinvitePointerTests()
    {
        Services.AddSingleton(_settings.Object);
    }

    [Fact]
    [Trait("Verifies", "ROLES-022")]
    public void ItShowsWhileThePermissionIsActuallyMissing()
    {
        var pointer = Render();

        Assert.Contains("can't hand out roles", pointer.Markup);
        Assert.Contains("oauth2/authorize?client_id=1", pointer.Markup);
        Assert.Contains("permissions=268782592", pointer.Markup);
    }

    [Fact]
    public void ItDisappearsOnceTheBotCanManageRoles()
    {
        Assert.Empty(Render(show: false).Markup.Trim());
    }

    [Fact]
    [Trait("Verifies", "ROLES-022")]
    public void ADismissedPointerStaysGoneAndNeverFlashes()
    {
        _settings.Setup(s => s.GetSetting(DiscordReinvitePointer.KeyFor(CommunityId),
            It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("true");

        Assert.Empty(Render().Markup.Trim());
    }

    [Fact]
    [Trait("Verifies", "ROLES-022")]
    public void DismissingItForOneCommunityLeavesItShowingForAnother()
    {
        _settings.Setup(s => s.GetSetting(DiscordReinvitePointer.KeyFor(Guid.NewGuid()),
            It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("true");

        Assert.Contains("can't hand out roles", Render().Markup);
    }

    [Fact]
    [Trait("Verifies", "ROLES-022")]
    public async Task DismissingWritesTheSettingAndHidesIt()
    {
        var pointer = Render();

        await pointer.Find("[data-testid=discord-reinvite-dismiss]").ClickAsync(new MouseEventArgs());

        _settings.Verify(s => s.SetSetting(DiscordReinvitePointer.KeyFor(CommunityId), "true",
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(pointer.Markup.Trim());
    }
}
