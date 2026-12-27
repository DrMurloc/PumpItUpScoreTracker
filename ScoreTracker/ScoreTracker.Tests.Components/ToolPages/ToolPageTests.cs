using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class ToolPageTests : ToolPageTestBase
{
    private static readonly TimeSpan AMinute = TimeSpan.FromMinutes(1);

    private static MadeUpTool InTrouble() => new MadeUpTool().TurnedDown().Sending(WebhookMode.ScorePush).WithLinks(2).WithKey(lastUsed: Now, expires: Now.AddDays(9.5)).Calls(8765, AMinute)
        .Ran(ToolActivityKind.RateLimited, 2 * AMinute, 41, "production").Answered(500, 3 * AMinute).Delivered(4 * AMinute);

    private static string? Link(IRenderedFragment page, string words) => page.FindAll("a").Single(a => a.TextContent.Trim() == words).GetAttribute("href");

    private static IElement Button(IRenderedFragment page, string words) => page.FindAll("button").Single(button => button.TextContent.Trim() == words);

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public void AToolsPageIsItsNameItsChipAndThreeStopsWithTheirLines()
    {
        ThereIs(InTrouble());

        var page = Open<ConsoleTool>(Address);

        Assert.Equal(("Arrow Almanac", "Turned down"), (Text(page, "h1"), Text(page, ".tp-chips .piu-tag")));
        Assert.Equal("The lines of Arrow Almanac", page.Find(".piu-linemap").GetAttribute("aria-label"));
        Assert.Equal(new[] { "1,116", "players", "share with it, besides you", "Ways in" }, Texts(page, ".stop:first-of-type > .n, .stop:first-of-type .words > *, .stop:first-of-type > .opens"));
        Assert.Equal(new[] { "players", "PIU Scores", "Your tool" }, Texts(page, ".stop .words > b"));
        Assert.Equal(new[] { "Ways in", "What ran", "Code for it" }, Texts(page, ".stop > .opens"));
        Assert.Equal(new[] { "directory broken danger", "all picked", "links picked", "key picked caution", "hooks broken danger" },
            page.FindAll(".strand").Select(line => $"{line.GetAttribute("data-strand")!.Split('-')[0]} {line.GetAttribute("data-wire")} {line.GetAttribute("data-tone")}".Trim()));
        Assert.Equal(new[] { $"{Address}#directory", $"{Address}/players#all", $"{Address}/players", $"{Address}/api", $"{Address}/webhooks" }, page.FindAll(".strand").Select(line => Regex.Replace(line.GetAttribute("href")!, "#[0-9a-f-]{36}$", "", RegexOptions.None, TimeSpan.FromSeconds(1))));
        Assert.Equal(new[] { $"{Address}/players", $"{Address}/insights", $"{Address}/code" }, page.FindAll("a.stop").Select(stop => stop.GetAttribute("href")));
        Assert.Equal(2 * 14, page.FindAll(".piu-smallbars > i").Count);
        Assert.NotNull(page.Find("[data-strand^=key]").GetAttribute("data-back"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void WhatNeedsTheMakerStandsAboveWhatRan()
    {
        ThereIs(InTrouble());

        var page = Open<ConsoleTool>(Address);

        Assert.Equal(new[] { "1 of the last 2 deliveries failed", "The listing was turned down", "production expires in 9 days", "Turned away 41 times in 24 hours for asking too fast" }, Texts(page, ".tp-needs .title"));
        Assert.Equal("Since 27 Dec 2026 UTC: 1 got a 500. After five tries one isn’t sent again, but its scores are still in the API.", Text(page, ".tp-needs .note"));
        Assert.Equal($"{Address}/webhooks#failed", Link(page, "See them"));
        Assert.Equal(new[] { "What needs you" }, page.FindAll(".tp-home > .tp-needs ul").Select(list => list.GetAttribute("aria-label")));
        Assert.Equal("What ran", Text(page, ".tp-needs + .piu-panel h2"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    [Trait("Verifies", "INSIGHT-008")]
    public void NothingStandsAboveWhatRanWhenNothingNeedsTheMaker()
    {
        ThereIs(new MadeUpTool().WithKey());

        var page = Open<ConsoleTool>(Address);

        Assert.Empty(page.FindAll(".tp-needs"));
        Assert.Equal("Nothing yet. Every call and every delivery is counted here.", Text(page, ".tp-home .piu-empty").Replace(".Every", ". Every"));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-007")]
    [Trait("Verifies", "INSIGHT-008")]
    public void WhatRanShowsWhatTheServerAnsweredAndWhen()
    {
        ThereIs(InTrouble().Waits(TimeSpan.Zero));

        var page = Open<ConsoleTool>(Address);

        Assert.Equal(new[] { "On its way", "production: 8,765 API calls", "production: turned away 41 times", "Delivery rejected", "Delivered" }, Texts(page, ".tp-ran li > span"));
        Assert.Equal(new[] { "", "", "", "500", "200" }, page.FindAll(".tp-ran li").Select(line => line.QuerySelector("b")?.TextContent ?? ""));
        Assert.Equal(new[] { false, false, true, true, false }, page.FindAll(".tp-ran li").Select(line => line.HasAttribute("data-bad")));
        Assert.Equal("2026-12-27T15:29:00Z", page.FindAll(".tp-ran time")[1].GetAttribute("datetime"));
    }

    [Fact]
    public void WhileItLoadsNoLineSaysAnythingItDoesNotKnow()
    {
        var answer = new TaskCompletionSource<ToolPageRecord?>();
        Mediator.Setup(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>())).Returns(answer.Task);

        var page = Open<ConsoleTool>(Address);

        Assert.Single(page.FindAll(".tp-waits [aria-busy=true]"));
        Assert.Empty(page.FindAll(".strand"));
        Assert.DoesNotContain("Nothing", page.Markup);

        answer.SetResult(new MadeUpTool().Page());
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll(".strand")));
        Assert.Empty(page.FindAll(".tp-waits"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    [Trait("Verifies", "INSIGHT-001")]
    public void InsightsIsTheSamePageWithPiuScoresOpen()
    {
        ThereIs(InTrouble());

        var page = Open<ConsoleInsights>($"{Address}/insights");

        Assert.Equal("PIU Scores", Text(page, "[aria-current=true] .words"));
        Assert.Equal("What ran", Text(page, ".tp-needs + .piu-panel h2"));
        Mediator.Verify(m => m.Send(It.IsAny<GetToolActivitySummaryQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolActivityQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public async Task PressingALineKeepsThePictureAndAsksForNothing()
    {
        ThereIs(InTrouble());
        var page = Open<ConsoleTool>(Address);
        var shown = page.FindComponent<ToolPage>();

        await page.InvokeAsync(() => shown.Instance.Turn($"http://localhost{Address}/insights"));

        Assert.Equal("PIU Scores", Text(page, "[aria-current=true] .words"));
        await page.InvokeAsync(() => shown.Instance.Turn($"http://localhost{Address}"));
        Assert.Empty(page.FindAll("[aria-current=true]"));
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        var start = Script.VerifyInvoke("start");
        Assert.Equal(new[] { Address, $"{Address}/insights" }, (string[])start.Arguments[2]!);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    public void ALineWhoseInsideIsNotBuiltYetOpensTheSectionOfToday()
    {
        ThereIs(InTrouble());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { InTrouble().Page().Tool });

        var page = Open<ConsoleTool>($"{Address}#directory");

        Assert.Empty(page.FindAll(".tp-page"));
        Assert.Single(page.FindAll(".ct-console-head"));

        Nav.NavigateTo(Address);
        page.WaitForAssertion(() => Assert.Single(page.FindAll(".tp-page")));
        Assert.Empty(page.FindAll(".ct-console-head"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-013")]
    [Trait("Verifies", "CONSOLE-025")]
    public void AMakerWithoutDiscordIsToldFirstAndComesBackToTheSameAddress()
    {
        ThereIs(new MadeUpTool().WithoutDiscord().TurnedDown());

        var page = Open<ConsoleInsights>($"{Address}/insights");

        Assert.Equal("Only you can use this tool right now.", Texts(page, ".tp-needs .title")[0]);
        var back = $"/Login/Discord/Link?returnUrl={Uri.EscapeDataString($"{Address}/insights")}";
        Assert.Equal(new[] { back, back }, page.FindAll("a[data-discord]").Select(link => link.GetAttribute("href")));
        Assert.Single(page.FindAll(".stop .act a[data-discord]"));
        Assert.Equal(new[] { $"{Address}/insights", $"{Address}/code" }, page.FindAll("a.stop").Select(stop => stop.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-002")]
    [Trait("Verifies", "REVIEW-010")]
    public void TheOwnerOnSomebodyElsesToolHasTheBannerAndNothingOfTheirOwn()
    {
        SignedInAs(Owner.Id, "Owner");
        ThereIs(new MadeUpTool().WithoutDiscord());

        var page = Open<ConsoleTool>(Address);

        Assert.Equal("You’re editing NIGHTJAR’s tool as an admin. NIGHTJAR isn’t told.", Text(page, ".piu-notice"));
        Assert.Empty(page.FindAll("[data-discord]"));
        Assert.Equal(new[] { "Change its name or description", "Delete Arrow Almanac" }, Texts(page, "[role=menuitem]"));
        Assert.Equal($"/Admin/CommunityTools#{Id}", Link(page, "Tool Review"));
        Assert.StartsWith("It’s NIGHTJAR’s tool. ", Text(page, ".tp-reads"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public void MoreLeadsToTheSameLineOfAnotherToolOfTheirs()
    {
        ThereIs(new MadeUpTool().BesideMine("Pad Finder", ToolVisibility.PendingApproval));

        var page = Open<ConsoleInsights>($"{Address}/insights");

        Assert.Equal(new[] { "Pad Finder Awaiting review", "Change its name or description", "Make another tool", "Delete Arrow Almanac" }, Texts(page, "[role=menuitem]").Select(row => row.Replace("FinderAwaiting", "Finder Awaiting")));
        Assert.Equal($"/Developers/{OtherId}/insights", page.Find("[role=menuitem]").GetAttribute("href"));
        Assert.Equal((ToolAddress.AnotherTool, $"{Address}#directory", "/Developers"), (Link(page, "Make another tool"), Link(page, "Change its name or description"), Link(page, "Your tools")));
        Assert.Equal($"{Address}#directory", Link(page, "Edit"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-017")]
    [InlineData(1116, false, ToolVisibility.Private, "Its keys stop working, its webhooks stop firing, and the 1,116 players connected to it lose access. None of it can be brought back.")]
    [InlineData(1, false, ToolVisibility.Private, "Its keys stop working, its webhooks stop firing, and the one player connected to it loses access. None of it can be brought back.")]
    [InlineData(0, false, ToolVisibility.Public, "Its keys stop working and its webhooks stop firing. None of it can be brought back.")]
    [InlineData(0, true, ToolVisibility.Public, "It leaves the directory. None of it can be brought back.")]
    [InlineData(0, true, ToolVisibility.Private, "None of it can be brought back.")]
    public void DeleteSaysWhatStops(int players, bool isOnlyASite, ToolVisibility visibility, string says)
    {
        ThereIs(new MadeUpTool().With(t => t with { ConnectedPlayers = players, Kind = isOnlyASite ? ToolKind.ListingOnly : ToolKind.Integrated, Visibility = visibility }));

        var page = Open<ConsoleTool>(Address);

        Assert.Equal(("Delete Arrow Almanac?", says), (Text(page, "dialog h2"), Text(page, ".tp-reads")));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-017")]
    [InlineData(true, "/Developers")]
    [InlineData(false, "/Admin/CommunityTools")]
    public async Task OnlyDeleteToolInTheDialogDeletesAndLeadsBack(bool isMine, string leadsTo)
    {
        if (!isMine) SignedInAs(Owner.Id, "Owner");
        ThereIs(new MadeUpTool());
        var page = Open<ConsoleTool>(Address);
        Assert.Equal("close", Button(page, "Keep it").GetAttribute("command"));
        Mediator.Verify(m => m.Send(It.IsAny<DeleteToolCommand>(), It.IsAny<CancellationToken>()), Times.Never);

        await Button(page, "Delete tool").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new DeleteToolCommand(Id), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(leadsTo, At);
        Assert.Contains("Arrow Almanac is gone", JSInterop.Invocations.SelectMany(call => call.Arguments).Select(given => given?.ToString() ?? "").Aggregate("", string.Concat));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-017")]
    public async Task ADeleteThatDoesNotGetThroughSaysSoAndReadsThePageAgain()
    {
        ThereIs(new MadeUpTool());
        var page = Open<ConsoleTool>(Address);
        Mediator.Setup(m => m.Send(It.IsAny<DeleteToolCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("No server"));

        await Button(page, "Delete tool").ClickAsync(new MouseEventArgs());

        Assert.Equal(Address, At);
        Assert.False(Button(page, "Delete tool").HasAttribute("aria-busy"));
        Assert.DoesNotContain("No server", page.Markup);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-001")]
    [Trait("Verifies", "INSIGHT-001")]
    public void SomebodyElsesToolAnswersLikeOneThatDoesNotExist()
    {
        var page = Open<ConsoleInsights>($"{Address}/insights");

        Assert.Equal("That tool doesn’t exist, or isn’t yours.", Text(page, "h1"));
        Assert.Empty(page.FindAll(".piu-linemap"));
        Assert.Equal("/CommunityTools", Link(page, "Community Tools"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-001")]
    [InlineData("")]
    [InlineData("/insights")]
    public void ASignedOutVisitorGoesToSignInAndBackBeforeAnythingIsRead(string section)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        if (section == "") Open<ConsoleTool>(Address + section);
        else Open<ConsoleInsights>(Address + section);

        Assert.Equal($"/Login?returnUrl={Uri.EscapeDataString(Address + section)}", At);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public void AListingOnlyToolEndsAtItsSite()
    {
        ThereIs(new MadeUpTool().OnlyASite().Listed(clicks: 88).Ran(ToolActivityKind.DirectoryClicked, AMinute, 3));

        var page = Open<ConsoleTool>(Address);

        Assert.Equal(new[] { "directory", "visits" }, page.FindAll(".strand").Select(line => line.GetAttribute("data-strand")));
        Assert.Equal(new[] { $"{Address}/insights", "https://padfinder.example" }, page.FindAll("a.stop").Select(stop => stop.GetAttribute("href")));
        Assert.Equal("Players", Text(page, "div.stop"));
        Assert.Equal(new[] { "3 clicks in the directory" }, Texts(page, ".tp-ran li > span"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-011")]
    [InlineData("/api")]
    [InlineData("/players")]
    [InlineData("/players#all")]
    [InlineData("/webhooks")]
    [InlineData("/code")]
    public void TheOtherAddressesOfAListingOnlyToolSayThatNothingRunsThere(string section)
    {
        ThereIs(new MadeUpTool().OnlyASite());
        Nav.NavigateTo(Address + section);

        var page = RenderComponent<ToolPage>();

        Assert.Equal("This tool is only a site. It has no key, and nothing is sent to it.", Text(page, ".tp-none"));
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhileTheToggleIsOffTheConsoleIsTheOneOfToday(FeatureState state)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        var tool = InTrouble().Page().Tool;
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { tool });
        Mediator.Setup(m => m.Send(It.IsAny<GetToolQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(tool);
        Mediator.Setup(m => m.Send(It.IsAny<GetToolActivitySummaryQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ToolActivitySummary(1, 2, 41, 1116, 8765, 0));
        Mediator.Setup(m => m.Send(It.IsAny<GetToolActivityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(InTrouble().Waits(TimeSpan.Zero).Page().Activity);

        var insights = Open<ConsoleInsights>($"{Address}/insights");
        var console = Open<ConsoleTool>(Address);

        Assert.Empty(insights.FindAll(".tp-page"));
        Assert.Empty(console.FindAll(".tp-page"));
        Assert.Contains("Key production: 8765 API calls", insights.Markup);
        Assert.Equal(4, insights.FindAll(".olb-rank-card").Count(row => row.TextContent.Contains("Delivery rejected")));
        Assert.DoesNotContain("On its way", insights.Markup);
        Assert.Contains("Ask to be listed", console.Markup);
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetMyToolNamesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
