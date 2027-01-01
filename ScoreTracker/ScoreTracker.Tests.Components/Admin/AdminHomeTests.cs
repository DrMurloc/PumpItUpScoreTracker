using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class AdminHomeTests : AdminTestBase
{
    private const string Season = "rollup-season-stats";

    private IRenderedFragment Open(string address = "/Admin") => Open<AdminHome>(address);

    private static string Heading(IRenderedFragment page) => Words(page.Find("h1"));

    private static string Note(IRenderedFragment page) => Words(page.Find(".ad-hero .note"));

    private static string[] NewsOf(IRenderedFragment page, string part) => page.FindAll($".part[data-node={part}] .news").Select(Words).ToArray();

    private static AngleSharp.Dom.IElement[] Lines(IRenderedFragment page) => page.FindAll(".ad-news > li").ToArray();

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    public void TheLatestCrashIsTheFirstSentenceWithItsReasonWhenAndTheJob()
    {
        GivenRun(Run("process-account-purges", Now.AddHours(-5), RunOutcome.Crashed, error: "boom\nand more"));
        GivenRun(Run(Season, new DateTimeOffset(2026, 12, 24, 10, 45, 35, TimeSpan.Zero), RunOutcome.Crashed, error: "A chart was missing"));

        var page = Open();

        Assert.Equal(("Season ratings crashed", "A chart was missing, 5:45 AM."), (Heading(page), Note(page)));
        var see = page.Find(".ad-hero a");
        Assert.Equal(("See the job", "/Admin/Ratings/rollup-season-stats"), (Words(see), see.GetAttribute("href")));
        var line = Assert.Single(Lines(page));
        Assert.Contains("Account deletions crashed boom, 5:00 AM.", Words(line));
        Assert.Equal("/Admin/Players/process-account-purges", line.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    public void ARunThatWasCutOffSaysSo()
    {
        GivenRun(Run("recalculate-chart-similarity", Now.AddMinutes(-20), RunOutcome.CutShort));

        Assert.Equal(("Charts like this was cut off by a restart", "A restart cut it off, 9:40 AM."), (Heading(Open()), Note(Open())));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    public void AJobThatHasFinishedSinceIsNoTroubleAnyMore()
    {
        GivenRun(Run("process-pass-tier-list", Now.AddHours(-5)), lastBrokeAt: new DateTimeOffset(2026, 12, 12, 9, 33, 51, TimeSpan.Zero));

        var page = Open();

        Assert.Equal(("Everything is fine", "No job has crashed since 12 December. 2 things wait for you, each at its part."), (Heading(page), Note(page)));
        Assert.Empty(Lines(page));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    public void WithNothingAtAllItSaysThatNothingWaits()
    {
        GivenRun(Run("Backfill max combos", Now.AddDays(-1), kind: RunKind.Press), isHidden: true);
        GivenRun(Run("Backfill stage break causes", Now.AddDays(-1), kind: RunKind.Press), isHidden: true);

        Assert.Equal(("Everything is fine", "Nothing waits for you."), (Heading(Open()), Note(Open())));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    public void CrashedWorkThatNobodyStartedAndAButtonThatWentAreNoTrouble()
    {
        GivenRun(Run("ScoreTracker.Example.HighlightsConsumer", Now.AddHours(-1), RunOutcome.Crashed, RunKind.OnItsOwn, "boom"));
        GivenRun(Run("Refresh popularity", Now.AddHours(-1), RunOutcome.Crashed, RunKind.Press, "boom"));

        Assert.Equal("Everything is fine", Heading(Open()));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    public void BeforeItKnowsItShowsTheMapAndNeverSaysFine()
    {
        var last = new TaskCompletionSource<IReadOnlyList<LastRunRecord>>();
        Mediator.Setup(m => m.Send(It.IsAny<MediatR.IRequest<IReadOnlyList<LastRunRecord>>>(), It.IsAny<CancellationToken>())).Returns(last.Task);

        var page = Open();

        Assert.Equal("true", page.Find("h1").GetAttribute("aria-busy"));
        Assert.DoesNotContain("fine", page.Find(".ad-hero").TextContent);
        Assert.Equal(9, page.FindAll(".part").Count);
        Assert.Empty(page.FindAll(".figure"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-002")]
    public void TheMapHasNinePartsInThreeColumnsAndTheSiteUnderThem()
    {
        var page = Open();

        Assert.Equal(["Other people’s servers", "What comes in", "What’s made of it", "Who gets it", "Other people’s servers"], page.FindAll(".piu-partmap .head").Select(Words));
        Assert.Equal(["/Admin/Imports", "/Admin/Boards", "/Admin/Charts", "/Admin/Ratings", "/Admin/TierLists", "/Admin/Events", "/Admin/Tools", "/Admin/Discord", "/Admin/Players"], page.FindAll(".piu-partmap .part").Select(part => part.GetAttribute("href")));
        Assert.Equal("/Admin/Site", page.Find(".ground").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-002")]
    public void TheSiteSaysItsRestartsOfADay()
    {
        Starts = [new SiteStartRecord(new DateTimeOffset(2026, 12, 24, 14, 47, 0, TimeSpan.Zero), "a", false), new SiteStartRecord(new DateTimeOffset(2026, 12, 24, 3, 20, 0, TimeSpan.Zero), "a", true)];

        Assert.Equal("2 restarts in 24 hours, last 9:47 AM", Words(Open().FindAll(".figure")[2]));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-004")]
    public void APartSaysWhatBrokeFirstWithHowOftenThenWhatWaits()
    {
        GivenRun(Run("process-account-purges", Now.AddHours(-3), RunOutcome.Crashed, error: ATimeout), 3);
        GivenRun(Run("collect-translation-batches", Now.AddHours(-1), RunOutcome.Crashed, error: ATimeout));
        GivenRun(Run("Backfill max combos", Now.AddMinutes(-3), RunOutcome.Crashed, RunKind.Press, ATimeout), 2);
        (Comments, Translations) = (1, Translations with { Failed = 2 });

        var page = Open();

        Assert.Equal(["Fetch translations crashed 9:00 AM", "Account deletions crashed 3 times, 7:00 AM", "1 reported comment"], NewsOf(page, "Players"));
        Assert.Equal(["Your press Backfill max combos crashed twice, 9:57 AM", "2 one-time presses left"], NewsOf(page, "Imports"));
        Assert.Empty(NewsOf(page, "Discord"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-004")]
    public void TheLastPressThatIsOwedHasItsName()
    {
        GivenRun(Run("Backfill max combos", Now.AddDays(-1), kind: RunKind.Press), isHidden: true);

        Assert.Equal(["Press owed: backfill stage break causes"], NewsOf(Open(), "Imports"));
    }

    [Theory]
    [InlineData(1, "1 player may have a new tag|1 chart the import couldn’t find|A week failed at its last step", "1 name without a chart", "1 tool to approve", "1 reported comment|1 failed translation")]
    [InlineData(3, "3 players may have a new tag|3 charts the import couldn’t find|3 weeks failed at their last step", "3 names without a chart", "3 tools to approve", "3 reported comments|3 failed translations")]
    [Trait("Verifies", "ADMIN-005")]
    public void WhatWaitsStandsInItsPart(int count, string boards, string charts, string tools, string players)
    {
        (Boards, Names, Tools, Comments, Translations) = (new BoardsUpkeepRecord(count, count, count, null), count, count, count, Translations with { Failed = count });

        var page = Open();

        Assert.Equal((boards, charts, tools, players), (string.Join('|', NewsOf(page, "Boards")), string.Join('|', NewsOf(page, "Charts")), string.Join('|', NewsOf(page, "Tools")), string.Join('|', NewsOf(page, "Players"))));
        Assert.Equal("9 things wait for you, each at its part.", Note(page));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-006")]
    public void PressingAServerAsksWhatItWouldTakeWithIt()
    {
        GivenRun(Run(Season, Now.AddHours(-4), RunOutcome.Crashed, error: ATimeout));
        Assert.Equal("/Admin?see=piugame", Open().Find(".server[data-node=piugame]").GetAttribute("href"));

        var page = Open("/Admin?see=piugame");

        Assert.Equal("If PIUGAME stops", Heading(page));
        Assert.Equal("Imports, the PIUGAME sign-in and the official boards all read from it. Right now it answers.", Note(page));
        Assert.Equal(["Nobody can import, or sign in with PIUGAME"], NewsOf(page, "Imports"));
        Assert.Equal(["Reads the boards Sunday at 11:30 AM"], NewsOf(page, "Boards"));
        Assert.Equal(["Only typed scores move a rating", "Built from the scores already here", "Weekly boards get no imported scores", "Nothing to send them", "No session cards to post"],
            new[] { "Ratings", "TierLists", "Events", "Tools", "Discord" }.SelectMany(part => NewsOf(page, part)));
        Assert.Equal(["Charts", "Players"], page.FindAll(".part[data-back]").Select(part => part.GetAttribute("data-node")).Order());
        Assert.Equal("/Admin", page.Find(".server[data-node=piugame]").GetAttribute("href"));
        Assert.Equal("Chart analysis comes from it, once a week. The site doesn’t measure whether it answers.", Note(Open("/Admin?see=piu-center")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-006")]
    public void AnAddressThatNamesNoServerIsTheWholeMap() => Assert.Equal("Everything is fine", Heading(Open("/Admin?see=nobody")));

    [Fact]
    [Trait("Verifies", "ADMIN-020")]
    public async Task WhatIsTypedIsFoundAndLightsItsPartsOnTheMap()
    {
        var page = Open();
        Mediator.Verify(m => m.Send(It.IsAny<GetToolsInBriefQuery>(), It.IsAny<CancellationToken>()), Times.Never);

        await page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "credential" });

        Assert.Equal("1 thing found", Words(page.Find(".ad-found [role=status]")));
        var found = page.Find(".ad-found li");
        Assert.Contains("Make every saved PIUGAME password useless", Words(found));
        Assert.Contains("was “Cycle all credential keys”", Words(found));
        Assert.Equal("/Admin/Players?do=cycle-keys", found.QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal(["Players"], page.FindAll(".part[data-found]").Select(part => part.GetAttribute("data-node")));
        Assert.Equal(8, page.FindAll(".part[data-back]").Count);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-020")]
    public async Task EnterOpensTheFirstAndAnEmptyBoxShowsTheWholeMapAgain()
    {
        var page = Open();
        await page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "roll now" });
        await page.Find("input").TriggerEventAsync("onwriting", new ScoreTracker.Components.WritingEventArgs { ByEnter = true });

        Assert.EndsWith("/Admin/Ratings?do=roll-season", Services.GetRequiredService<FakeNavigationManager>().Uri);

        await page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "" });
        Assert.Empty(page.FindAll(".ad-found"));
        Assert.Empty(page.FindAll(".part[data-back]"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-020")]
    public async Task EnterRightAfterTypingWaitsForWhatIsBeingLookedUp()
    {
        var tools = new TaskCompletionSource<IReadOnlyList<ToolInBriefRecord>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetToolsInBriefQuery>(), It.IsAny<CancellationToken>())).Returns(tools.Task);
        var page = Open();

        var typed = page.Find("input").ChangeAsync(new ChangeEventArgs { Value = "roll now" });
        var enter = page.Find("input").TriggerEventAsync("onwriting", new ScoreTracker.Components.WritingEventArgs { ByEnter = true });
        tools.SetResult([]);
        await Task.WhenAll(typed, enter);

        Assert.EndsWith("/Admin/Ratings?do=roll-season", Services.GetRequiredService<FakeNavigationManager>().Uri);
    }

    [Theory]
    [Trait("Verifies", "ADMIN-011")]
    [InlineData("Look for a new patch", "usually at once")]
    [InlineData("Bring in a new patch", "usually some minutes")]
    [InlineData("Look for step files", "usually at once")]
    [InlineData("Work out step charts", "usually about an hour")]
    public void APressAtTheTopOfChartsSaysHowLongItUsuallyTakesToo(string press, string usually)
    {
        GivenRun(Run(press, Now, kind: RunKind.Press) with { BeganAt = Now.AddMinutes(-2), EndedAt = null, Outcome = null, Longest = null });

        Assert.Contains(usually, Words(Assert.Single(Lines(Open()))));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task APressThatRunsOrHasFinishedStandsThereUntilItIsHidden()
    {
        var running = Run("Re-price Rise ratings", Now, kind: RunKind.Press) with { BeganAt = Now.AddMinutes(-2), EndedAt = null, Outcome = null, Longest = null };
        GivenRun(running);
        var finished = GivenRun(Run("process-scores-tier-list", Now.AddMinutes(-30), kind: RunKind.Press, seconds: 130));

        var page = Open();
        var lines = Lines(page).Select(Words).ToArray();

        Assert.Equal(2, lines.Length);
        Assert.StartsWith("Re-price Rise ratings", lines[0]);
        Assert.Contains("usually minutes, 13 for Phoenix", lines[0]);
        Assert.Equal("/Admin/Ratings?do=reprice&mix=Rise", Lines(page)[0].QuerySelector("a.piu-btn")!.GetAttribute("href"));
        Assert.Contains("Score tier lists", lines[1]);
        Assert.Contains("Finished 9:30 AM, after 2 min", lines[1]);

        await HearAsync(running with { EndedAt = Now, Outcome = RunOutcome.Finished });
        Assert.Contains("Finished 10:00 AM, after 2 min", Words(Lines(page)[0]));

        await Lines(page)[1].QuerySelectorAll("button").Single().ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Mediator.Verify(m => m.Send(new HideRunCommand(finished.Id), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-024")]
    public void TheDayAndTheTimeAreEasternAndUtcStandsAtTheFoot()
    {
        var page = Open();

        Assert.Equal("Admin · Thursday 24 December, 10:00 AM", Words(page.Find(".piu-eyebrow")));
        Assert.Equal("Times are US Eastern. It’s 15:00 UTC.", Words(page.Find(".ad-foot")));
    }
}
