using System.Linq;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class HealthOnThePagesTests : AdminTestBase
{
    private static readonly DateTimeOffset NineAm = new(2026, 12, 24, 14, 0, 0, TimeSpan.Zero);

    private IRenderedFragment OpenPart(string part) => Open<PartPage>($"/Admin/{part}", ("Part", part));

    private IRenderedFragment OpenDatabase() => Open<DatabasePage>("/Admin/Site/database");

    private static AngleSharp.Dom.IElement Panel(IRenderedFragment page, string title) => page.FindAll(".piu-panel").Single(panel => panel.QuerySelector("h2")?.TextContent == title);

    private static string[] Lines(IRenderedFragment page) => page.FindAll(".ad-news > li").Select(Words).ToArray();

    private static string? Standing(IRenderedFragment page) => page.FindAll(".ad-head .fine").Select(Words).SingleOrDefault();

    private static AngleSharp.Dom.IElement[] Bars(AngleSharp.Dom.IElement panel, int track) => panel.QuerySelectorAll(".track")[track].QuerySelectorAll(".plot > i").ToArray();

    private RunRecord Fell(string name, DateTimeOffset at, RunKind kind = RunKind.Job)
    {
        var run = Run(name, at, RunOutcome.Crashed, kind, ATimeout, 30);
        Crashes = [.. Crashes, run];
        return run;
    }

    private void AnUnluckyMorning()
    {
        Telemetry = Measured((ago, hour) => ago == 1 ? hour with { Timeouts = 16, Slowest = TimeSpan.FromSeconds(1.6), ProcessorPercent = 71, MemoryGigabytes = 1 } : hour, hours: 14 * 24);
        Starts = [new SiteStartRecord(NineAm.AddMinutes(47), "b", false), new SiteStartRecord(NineAm.AddMinutes(-57), "a", false), new SiteStartRecord(NineAm.AddHours(-11), "a", false)];
        GivenRun(Fell("Clear Cache", NineAm.AddMinutes(57), RunKind.Press));
        GivenRun(Fell("rollup-season-stats", NineAm.AddHours(-3.25)));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-007")]
    public async Task TheSitesHoursStandOnOneScaleAndAnHourIsReadInWords()
    {
        AnUnluckyMorning();

        var page = OpenPart("Site");
        var hours = Panel(page, "How it’s doing");

        Assert.Equal(["Database timeouts", "Slowest 1 in 20 pages", "Restarts", "Crashes"], hours.QuerySelectorAll(".track > .name").Select(Words));
        Assert.Equal((24, "16", "danger"), (Bars(hours, 0).Length, Words(Bars(hours, 0)[22]), Bars(hours, 0)[22].GetAttribute("data-tone")));
        Assert.Equal(("1.6 s", "caution"), (Words(Bars(hours, 1)[22]), Bars(hours, 1)[22].GetAttribute("data-tone")));
        Assert.Equal((3, 2), (Bars(hours, 2).Length, Bars(hours, 3).Length));
        Assert.Contains("\"24 Dec, 9 AM to 10 AM\",\"16 timeouts\",\"slowest 1 in 20 pages: 1.6 s\",\"processor up to 71%\",\"memory 1.0 GB\",\"restarted 9:47 AM\",\"Clear the chart cache crashed 9:57 AM\",\"14:00 UTC\"",
            hours.QuerySelector(".piu-hourtracks")!.GetAttribute("data-says"));

        var spans = page.FindComponents<Segmented<int>>().Single();
        await spans.InvokeAsync(() => spans.Instance.ValueChanged.InvokeAsync(14 * 24));
        Assert.Equal(14 * 24, Bars(Panel(page, "How it’s doing"), 0).Length);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-007")]
    public void TheWallHasEachDaysTimeoutsAndTheSideTheSlowestPages()
    {
        AnUnluckyMorning();
        Telemetry = Telemetry! with { Hours = [.. Telemetry!.Hours, new SiteHourRecord(NineAm.AddDays(-20), 25, null, 0, null, null)], SlowestPages = [new PageSpeedRecord("/Leaderboards/Rankings", TimeSpan.FromMilliseconds(90), TimeSpan.FromSeconds(5.52))] };

        var page = OpenPart("Site");
        var row = page.FindAll(".amounts")[0];

        Assert.Equal("Database timeouts 16 today", Words(row));
        Assert.Equal(["caution"], row.QuerySelectorAll(".days > i[data-tone]").Select(day => day.GetAttribute("data-tone")));
        Assert.True(row.QuerySelectorAll(".days > i")[9].HasAttribute("data-tone"));
        Assert.Equal("/Leaderboards/Rankings 90 ms 5.5 s", string.Join(' ', Panel(page, "Slowest pages").QuerySelectorAll("tbody tr > *").Select(cell => cell.TextContent.Trim())));
        Assert.Equal(["The database is too slow 16 timeouts between 9 AM and 10 AM, 16 since yesterday. 2 things crashed on it, in 2 parts. The last one at 9:57 AM. Start nothing long now. Run what crashed again once an hour has gone by without a timeout. See the database"], Lines(page));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public void WhenAzureIsSilentTheSiteShowsWhatItWroteDownAndIsNeverCalledFine()
    {
        Telemetry = null;
        Starts = [new SiteStartRecord(Now.AddHours(-2), "b", false), new SiteStartRecord(Now.AddDays(-3), "a", false)];

        var page = OpenPart("Site");

        Assert.Equal("Can’t tell", Standing(page));
        Assert.Equal("The last 24 hours Azure isn’t answering, so speed and timeouts are unknown. The site wrote these down itself: Ask Azure again Database Answered at 10:00 AM Up Restart 8:00 AM", Words(Panel(page, "The last 24 hours")));
        Assert.Equal("Restarts 1 today", Words(Assert.Single(page.FindAll(".amounts"))));
        Assert.DoesNotContain(page.FindAll(".piu-panel h2"), title => title.TextContent == "Slowest pages");
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task OnlyThePartsThatNeedPiuGameCannotBeToldWithoutAzure()
    {
        Telemetry = null;

        Assert.Equal(("Can’t tell", "Can’t tell", "Fine", "Fine"), (Standing(OpenPart("Imports")), Standing(OpenPart("Boards")), Standing(OpenPart("Ratings")), Standing(OpenPart("Tools"))));
        var page = OpenPart("Imports");
        Assert.Equal(["Azure isn’t answering Whether PIUGAME answers is unknown for now. Ask Azure again"], Lines(page));

        Telemetry = Measured();
        await page.Find(".ad-news button").ClickAsync(new MouseEventArgs());
        Assert.Equal("Fine", Standing(page));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-001")]
    public void BeforeAzureAnswersOnlyWhatNeedsItWaits()
    {
        Azure = () => new TaskCompletionSource<TelemetryRecord?>().Task;

        Assert.Equal((null, null, "Fine"), (Standing(OpenPart("Site")), Standing(OpenPart("Imports")), Standing(OpenPart("Ratings"))));
        Assert.Equal(29, OpenPart("Site").FindAll(".piu-daywall a").Count);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-005")]
    public void WhatPiuGameTakesSaysSoOnItsPageUnlessItGoesOnWithoutIt()
    {
        Telemetry = Measured(server: (server, _, hour) => server == RemoteServer.PiuGame ? hour with { Failed = 20, Slowest = TimeSpan.FromSeconds(30) } : hour);

        Assert.StartsWith("PIUGAME isn’t answering", Assert.Single(Lines(OpenPart("Imports"))));
        Assert.StartsWith("PIUGAME isn’t answering", Assert.Single(Lines(OpenPart("Boards"))));
        Assert.Equal("Fine", Standing(OpenPart("Ratings")));
        Assert.Equal(["/Admin?see=piugame"], OpenPart("Imports").FindAll(".piu-hangson [data-condition=broken] > a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-005")]
    public void TheDatabaseIsMarkedBesideEveryPartAndACrashOnItLeadsThere()
    {
        AnUnluckyMorning();

        Assert.Equal(["/Admin/Site"], OpenPart("Discord").FindAll(".piu-hangson [data-condition=broken] > a").Select(link => link.GetAttribute("href")).Where(href => href!.EndsWith("Site", StringComparison.Ordinal)));
        var job = Open<JobPage>("/Admin/Ratings/rollup-season-stats", ("Part", "Ratings"), ("Job", "rollup-season-stats"));
        Assert.Equal(("See the database", "/Admin/Site/database"), (Words(job.Find(".ad-verdict .act > a")), job.Find(".ad-verdict .act > a").GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-008")]
    public async Task TheDatabasesPageHasItsDayWhatCrashedOnItWhatToDoAndTheRestartsBefore()
    {
        AnUnluckyMorning();
        GivenRun(Fell("process-account-purges", NineAm.AddHours(-2.5)));
        Runs.RemoveAll(last => last.Run.Name == "process-account-purges");
        GivenRun(Run("process-account-purges", NineAm.AddMinutes(30)));
        Fell("ScoreTracker.Example.HighlightsConsumer", NineAm, RunKind.OnItsOwn);

        var page = OpenDatabase();
        var fell = Panel(page, "What it took with it").QuerySelectorAll(".ad-row");

        Assert.Equal(("The database is too slow", "16 timeouts between 9 AM and 10 AM, 16 since yesterday. 2 things crashed on it, in 2 parts. The last one at 9:57 AM."), (Words(page.Find("h1")), Words(page.Find(".ad-head > p"))));
        Assert.Equal(["/Admin", "/Admin/Site"], page.FindAll(".ad-way a").Select(link => link.GetAttribute("href")));
        Assert.Equal(24, Bars(Panel(page, "How it went"), 0).Length);
        Assert.Equal(
        [
            "Clear the chart cache Charts · 9:57 AM, 14:57 UTC · gave up after 30 s · you pressed it", "Account deletions Players · 6:30 AM, 11:30 UTC · gave up after 30 s", "Season ratings Ratings · 5:45 AM, 10:45 UTC · gave up after 30 s"
        ], fell.Select(row => Words(row.QuerySelector(".words")!)));
        Assert.Equal(["Run again", "Ran since", "Run again"], fell.Select(row => Words(row.QuerySelector(".act")!)));
        Assert.All(fell, row => Assert.Contains(ATimeout, row.QuerySelector("pre")!.TextContent));
        Assert.Contains("look at what was running at 9:00 AM.", Words(Panel(page, "What to do")));
        Assert.StartsWith("What stands out The site restarted at 8:03 AM and 9:47 AM.", Words(Panel(page, "What stands out")));

        await fell[0].QuerySelector(".act button")!.ClickAsync(new MouseEventArgs());
        await page.FindAll(".ad-row")[2].QuerySelector(".act button")!.ClickAsync(new MouseEventArgs());
        Assert.Equal([("Clear Cache", typeof(ScoreTracker.Catalog.Contracts.Commands.ClearChartCacheCommand)), ("rollup-season-stats", typeof(RunJobNowCommand))], Pressed.Select(press => (press.Button, press.Messages.Single().GetType())));
    }

    public static TheoryData<string, string?, object?> EachKindOfPress => new()
    {
        { "Look for a new patch", null, new LookForPatchCommand() }, { "Bring in a new patch", "/Admin/Charts?do=bring-in", null }, { "Look for step files", null, new LookForStepFilesCommand() }, { "Work out step charts", null, new WorkOutStepChartsCommand() },
        { "Finish run", "/Admin/OfficialLeaderboards", null }, { "Upload PIU Center Snapshot", "/Admin/PiuCenter", null }, { "Re-price Rise Arcade ratings", null, new RecalculateMixRatingsCommand(MixEnum.RiseArcade) },
        { "Rebuild weekly highlights, Phoenix", null, new RebuildWeeklyHighlightsCommand(MixEnum.Phoenix) }, { "Rebuild weekly highlights", "/Admin/Boards?do=official-highlights", null }
    };

    [Theory]
    [MemberData(nameof(EachKindOfPress))]
    [Trait("Verifies", "HEALTH-008")]
    public async Task EveryPressThatFellCanBeRunAgainOnItsOwnMixOrLeadsToWhereItIsPressed(string name, string? href, object? message)
    {
        GivenRun(Fell(name, NineAm, RunKind.Press));
        GivenRun(Run(name, NineAm.AddMinutes(20), RunOutcome.Crashed, RunKind.Press, "Something else"));
        Telemetry = Measured((ago, hour) => ago == 1 ? hour with { Timeouts = 16 } : hour);
        var page = OpenDatabase();

        foreach (var words in new[] { "Run again", "Press it again" })
        {
            var button = page.FindAll(".ad-row :is(a, button)").Single(each => Words(each) == words);
            Assert.Equal(href, button.GetAttribute("href"));
            if (message == null) continue;
            Pressed.Clear();
            await (button.GetAttribute("commandfor") is { } ask ? page.Find($"#{ask.Replace(" ", "\\ ")} [data-yes]") : button).ClickAsync(new MouseEventArgs());
            Assert.Equal((name, message), (Assert.Single(Pressed).Button, Pressed[0].Messages.Single()));
            Runs.RemoveAll(last => last.Run.EndedAt == null);
            page = OpenDatabase();
        }

        var ids = page.FindAll("[id]").Select(each => each.Id).ToArray();
        Assert.Equal(ids.Distinct(), ids);
    }

    [Theory]
    [Trait("Verifies", "ADMIN-009")]
    [Trait("Verifies", "HEALTH-008")]
    [InlineData("Backfill seasons", RunKind.Press, "Count what a new season missed?", "It can’t be undone.")]
    [InlineData("rotate-daily-step", RunKind.Job, "Run Daily Step now?", "It posts to Discord, and it can’t be undone.")]
    public async Task WhatAsksBeforeItRunsAsksHereToo(string name, RunKind kind, string question, string says)
    {
        GivenRun(Fell(name, NineAm, kind));
        var page = OpenDatabase();

        var ask = page.Find(".ad-row > .act .ask");
        Assert.Equal((question, says), (Words(ask.QuerySelector("b")!), Words(ask.QuerySelector("small")!)));
        Assert.Equal(ask.ParentElement!.Id, page.Find(".ad-row > .act > button").GetAttribute("commandfor"));
        Assert.Empty(Pressed);

        await page.Find(".ad-row > .act [data-yes]").ClickAsync(new MouseEventArgs());
        Assert.Equal(name, Assert.Single(Pressed).Button);
    }

    [Theory]
    [Trait("Verifies", "ADMIN-021")]
    [Trait("Verifies", "HEALTH-008")]
    [InlineData(null)]
    [InlineData(RunOutcome.Finished)]
    [InlineData(RunOutcome.Crashed)]
    [InlineData(RunOutcome.CutShort)]
    public void TheRunsOfAButtonThatWentAreNoTroubleAndOfferNothingToPress(RunOutcome? how)
    {
        AnUnluckyMorning();
        foreach (var name in new[] { "Backfill max combos", "Backfill stage break causes" })
        {
            var run = Run(name, NineAm.AddMinutes(20), how ?? RunOutcome.Finished, RunKind.Press, how == RunOutcome.Crashed ? ATimeout : null);
            GivenRun(how == null ? run with { EndedAt = null, Outcome = null, Longest = null } : run);
            if (run.Broke) Crashes = [.. Crashes, run];
        }

        var (home, imports, site, database) = (Open<AdminHome>("/Admin"), OpenPart("Imports"), OpenPart("Site"), OpenDatabase());

        Assert.DoesNotContain("Backfill", home.Markup);
        Assert.Contains("2 things crashed on it, in 2 parts.", Words(home.Find(".ad-hero .note")));
        Assert.Equal("Fine", Standing(imports));
        Assert.Equal(["do-score-batches", "do-flush-overdue-score-batches", "do-count-scores", "do-reset-deep-scans"], imports.FindAll(".ad-row").Select(row => row.Id));
        Assert.Empty(imports.FindAll(".piu-workrun"));
        Assert.Equal(["Clear the chart cache", "Season ratings"], Panel(database, "What it took with it").QuerySelectorAll(".ad-row > .words > b").Select(Words));
        var said = Panel(site, "How it’s doing").QuerySelector(".piu-hourtracks")!.GetAttribute("data-says")!;
        Assert.Equal(how is RunOutcome.Crashed or RunOutcome.CutShort, said.Contains("\"Backfill max combos crashed 9:20 AM\",\"Backfill stage break causes crashed 9:20 AM\"", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-008")]
    public void AtAnyOtherTimeItIsTheSitesPage()
    {
        Assert.Equal("The site", Words(OpenDatabase().Find("h1")));

        Azure = () => new TaskCompletionSource<TelemetryRecord?>().Task;
        Assert.Equal("The database", Words(OpenDatabase().Find("h1")));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-009")]
    public void EveryToolSaysWhatItIsSentWhatItLosesAndHowItAnswers()
    {
        var reads = Tool("Set Planner", ToolVisibility.PendingApproval, players: 1, day: ago => Sent(0, calls: ago == 0 ? 50 : 0));
        ToolsInUse.AddRange(
        [
            Tool("Chart Digger"), Tool("Quick Notes", ToolVisibility.Private, WebhookMode.ScorePush, 2, ago => Sent(10, ago == 9 ? 1 : 0, slowest: .344)), reads,
            Tool("Example Tracker", mode: WebhookMode.PiuGameSession, players: 679, day: ago => ago == 13 ? Sent(0) : Sent(20, 11, 11, slowest: 10)), Tool("Folder Counter")
        ]);
        Telemetry = Measured() with { Tools = [new ToolCallsRecord(reads.Id, .004, TimeSpan.FromMilliseconds(621))] };

        var page = OpenPart("Tools");
        var tools = Panel(page, "Every tool");

        Assert.Equal(
        [
            "Example Tracker Public A PIUGAME session, handed over at each import. 679 players. Loses over half Answers in up to 10 s",
            "Quick Notes Private Scores, sent at each import. 2 players. Takes everything it’s sent Answers in up to 344 ms",
            "Set Planner Waiting for approval Reads the API. 1 player. Isn’t sent anything Reads the API: 0.4% refused or failed Slowest 1 in 20: 621 ms"
        ], tools.QuerySelectorAll(".ad-tools > li").Select(Words));
        Assert.Equal("Quiet for two weeks: Chart Digger, Folder Counter.", Words(tools.QuerySelector(".ad-quiet")!));
        Assert.Equal((14, 13, "--lost:0.55"), (tools.QuerySelectorAll("li:first-child .days > i").Length, tools.QuerySelectorAll("li:first-child .days > i[data-sent]").Length, tools.QuerySelectorAll("li:first-child .days > i")[13].GetAttribute("style")));
        Assert.Equal(["Example Tracker loses over half of what it’s sent Its server takes longer than 10 seconds to answer. A session is handed over once, so what’s lost is gone. I know"], Lines(page));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    [Trait("Verifies", "HEALTH-009")]
    public void WithManyToolsTwentyLinesOfTroubleFiftyToolsAndFiftyQuietNamesAreDrawnWithHowManyMoreThereAre()
    {
        ToolsInUse.AddRange(Enumerable.Range(1, 60).Select(i => Tool($"Example Tracker {i}", mode: WebhookMode.ScorePush, day: _ => Sent(10, i <= 25 ? 9 : 0))));
        ToolsInUse.AddRange(Enumerable.Range(1, 52).Select(i => Tool($"Folder Counter {i}")));

        var page = OpenPart("Tools");
        var tools = Panel(page, "Every tool");

        Assert.Equal((21, "And 5 more tools lose what they’re sent"), (Lines(page).Length, Lines(page)[^1]));
        Assert.Equal(50, tools.QuerySelectorAll(".ad-tools > li").Length);
        Assert.Equal(25, tools.QuerySelectorAll("[data-loses]").Length);
        Assert.Equal("And 10 more that were used.", Words(tools.QuerySelectorAll(".ad-quiet")[0]));
        Assert.EndsWith("Folder Counter 50 and 2 more.", Words(tools.QuerySelectorAll(".ad-quiet")[1]));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-009")]
    [InlineData(WebhookMode.ScorePush, 0, "Its server turns it down, or can’t be reached. Each is tried five times within about an hour, then it’s gone.")]
    [InlineData(WebhookMode.PiuGameSession, 5, "Its server takes longer than 10 seconds to answer. A session is handed over once, so what’s lost is gone.")]
    public void TheYellowLineSaysWhyAToolLosesWhatItIsSent(WebhookMode mode, int timedOut, string why)
    {
        ToolsInUse.Add(Tool("Example Tracker", mode: mode, day: _ => Sent(10, 10, timedOut)));

        Assert.Equal($"Example Tracker loses everything it’s sent {why} I know", Assert.Single(Lines(OpenPart("Tools"))));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-009")]
    public void TwoToolsOfOneNameHaveALineEach()
    {
        ToolsInUse.AddRange([Tool("Example Tracker", day: _ => Sent(10, 9)), Tool("Example Tracker", day: _ => Sent(10, 9))]);

        Assert.Equal(2, Lines(OpenPart("Tools")).Length);
        Assert.Equal(2, Lines(Open<AdminHome>("/Admin")).Length);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-010")]
    public void TheApiHasItsCallsWithTheirSharesAndASlowOneInYellow()
    {
        Telemetry = Measured() with
        {
            Api = [new ApiCallRecord("GET Charts/Get", .556, 0, TimeSpan.FromMilliseconds(111), TimeSpan.FromSeconds(4.1)), new ApiCallRecord("GET Players/GetOne", .004, .0203, TimeSpan.FromMilliseconds(464), TimeSpan.FromSeconds(3))]
        };

        var api = Panel(OpenPart("Tools"), "The API");

        Assert.Equal(["GET Charts/Get 56% none 111 ms 4.1 s", "GET Players/GetOne under 1% 2.0% 464 ms 3.0 s"], api.QuerySelectorAll("tbody tr").Select(row => string.Join(' ', row.Children.Select(cell => cell.TextContent.Trim()))));
        Assert.Equal("4.1 s", Assert.Single(api.QuerySelectorAll("[data-slow]")).TextContent);

        Telemetry = null;
        Assert.Equal("The API Calls and speeds come from Azure, which isn’t answering. Ask Azure again", Words(Panel(OpenPart("Tools"), "The API")));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-011")]
    public async Task IKnowOnTheToolsPagePutsTheLineAwayThereToo()
    {
        ToolsInUse.Add(Tool("Example Tracker", day: _ => Sent(10, 5)));
        var page = OpenPart("Tools");

        await page.Find(".ad-news button").ClickAsync(new MouseEventArgs());

        Assert.Empty(Lines(page));
        Assert.Equal("Fine", Standing(page));
        Assert.Contains("You know about Example Tracker.", Words(page.Find(".ad-known")));
        Assert.Contains("Loses about half", Words(page.Find(".ad-tools")));
    }
}
