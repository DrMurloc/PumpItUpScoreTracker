using Bunit;
using MediatR;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Components.CommunityTools;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class YourToolsTests : ToolPageTestBase
{
    private IRenderedComponent<Developers> Open(string address = "/Developers")
    {
        Nav.NavigateTo(address);
        return RenderComponent<Developers>();
    }

    private void ThereAreTwo()
    {
        ThereIs(new MadeUpTool().WithLinks(1).Sending(WebhookMode.ScorePush).Answered(500, TimeSpan.FromHours(1)).WithKey("nightly-sync", Now, Now.AddDays(10.5)));
        ThereIs(new MadeUpTool().OnlyASite().With(t => t with { Id = OtherId, Visibility = ToolVisibility.PendingApproval }));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-003")]
    [Trait("Verifies", "CONSOLE-004")]
    public void TwoToolsStandInAListEachWithItsPictureInSmall()
    {
        ThereAreTwo();

        var page = Open();

        Assert.Equal(("Your tools", "How each one stands, and the way into it."), (Text(page, "h1"), Text(page, ".piu-lede")));
        Assert.Equal("/Developers?new", page.FindAll("a").Single(link => link.TextContent.Trim() == "New tool").GetAttribute("href"));
        Assert.Equal(new[] { $"/Developers/{Id}", $"/Developers/{OtherId}" }, page.FindAll(".tp-mini").Select(row => row.GetAttribute("href")));
        Assert.Equal(new[] { "Arrow Almanac", "Pad Finder" }, Texts(page, ".tp-mini .name b"));
        Assert.Equal(new[] { "Not listed", "Awaiting review" }, Texts(page, ".tp-mini .name .piu-tag"));
        Assert.Equal(new[] { "1,116 players", "PIU Scores", "Your tool", "Players", "PIU Scores", "Your site" }, Texts(page, ".tp-mini .who"));
        Assert.Equal(new[] { "picked ", "broken danger", "waiting caution", "could-be " }, page.FindAll(".tp-mini .piu-line").Select(line => $"{line.GetAttribute("data-wire")} {line.GetAttribute("data-tone")}"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-004")]
    public void WhatNeedsTheMakerIsSaidUnderTheTool()
    {
        ThereAreTwo();

        var page = Open();

        Assert.Equal(new[] { "nightly-sync: expires in 10 days", "Score Push: failing" }, Texts(page, ".tp-mini .says > span"));
        Assert.Equal(new[] { "caution", "danger" }, page.FindAll(".tp-mini .says > span").Select(words => words.GetAttribute("data-tone")));
        Assert.Equal(new[] { "No email goes out, so this is the reminder." }, Texts(page, ".tp-mini .says > small"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-003")]
    public void OneToolIsOpenedAtOnce()
    {
        ThereIs(new MadeUpTool());

        Open();

        Assert.Equal(Address, At);
        Assert.True(Nav.History.First().Options.ReplaceHistoryEntry);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-003")]
    [InlineData(0, "/Developers")]
    [InlineData(1, "/Developers?new")]
    public async Task TheWizardIsThereForAFirstToolAndForAnotherOne(int tools, string address)
    {
        if (tools > 0) ThereIs(new MadeUpTool());

        var page = Open(address);

        var wizard = page.FindComponent<ToolSetupWizard>();
        Assert.Equal(address, At);

        ThereIs(new MadeUpTool().With(t => t with { Id = OtherId }));
        await page.InvokeAsync(() => wizard.Instance.OnFinished.InvokeAsync());
        Assert.Equal($"/Developers/{OtherId}", At);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-001")]
    public void ASignedOutVisitorGoesToSignInBeforeAnythingIsRead()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        Open();

        Assert.Equal($"/Login?returnUrl={Uri.EscapeDataString("/Developers")}", At);
        Mediator.Verify(m => m.Send(It.IsAny<GetMyToolNamesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void WhileTheToggleIsOffTheListIsTheOneOfToday()
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, FeatureState.SemiDark);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new MadeUpTool().Page().Tool, new MadeUpTool().With(t => t with { Id = OtherId }).Page().Tool });
        Mediator.Setup(m => m.Send(It.IsAny<GetToolApiKeysQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ApiKeyRecord>());

        var page = Open();

        Assert.Empty(page.FindAll(".tp-page"));
        Assert.Contains("Your tools, their keys, and how they hear about new scores.", page.Markup);
        Mediator.Verify(m => m.Send(It.IsAny<GetMyToolNamesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
