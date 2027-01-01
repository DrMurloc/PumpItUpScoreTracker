using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.Seasons.Contracts.Messages;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class PartPageTests : AdminTestBase
{
    private IRenderedFragment Open(string part, string query = "") => Open<PartPage>($"/Admin/{part}{query}", ("Part", part));

    private static AngleSharp.Dom.IElement Row(IRenderedFragment page, string id) => page.Find($"#do-{id}");

    private static AngleSharp.Dom.IElement PressOf(IRenderedFragment page, string id) => Row(page, id).QuerySelectorAll(".act > button").Single();

    private static Task AnswerAsync(IRenderedFragment page, string id) => Row(page, id).QuerySelector("[data-yes]")!.ClickAsync(new MouseEventArgs());

    private static string[] Panels(IRenderedFragment page, string where = "") => page.FindAll($"{where} .piu-panel h2").Select(Words).ToArray();

    [Fact]
    [Trait("Verifies", "ADMIN-007")]
    [Trait("Verifies", "ADMIN-022")]
    public void APartWithNothingToPressSaysSoAndIsFine()
    {
        var page = Open("Discord");

        Assert.Equal(("Discord", "The bot, title roles, session cards. There’s nothing to press by hand here.", "Fine"), (Words(page.Find("h1")), Words(page.Find(".ad-head > p")), Words(page.Find(".ad-head .fine"))));
        Assert.Equal(["By itself"], Panels(page, ".ad-two > div"));
        Assert.Equal(["do-sweep-discord-roles", "do-check-discord-gateway"], page.FindAll(".ad-job").Select(row => row.Id));
        Assert.Equal(["/Admin"], page.FindAll(".ad-way a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-007")]
    [Trait("Verifies", "HEALTH-005")]
    public void WhatBrokeIsAtTheTopAndFirstAmongTheJobsAndTheButtonsThatWaitComeFirst()
    {
        GivenRun(Run("process-account-purges", Now.AddHours(-3), RunOutcome.Crashed, error: ATimeout));
        GivenRun(Run("rollup-season-stats", Now.AddHours(-4), RunOutcome.Crashed, error: ATimeout));
        Translations = Translations with { Failed = 3 };

        var page = Open("players");

        Assert.Empty(page.FindAll(".fine"));
        Assert.Equal("Account deletions crashed Not its own fault: the database is too slow. Start nothing long now. Run what crashed again once an hour has gone by without a timeout. See the database", Words(page.FindAll(".ad-news > li").Single()));
        Assert.Equal("do-process-account-purges", page.Find(".ad-job").Id);
        Assert.Equal("do-translate-retry", page.Find(".ad-row").Id);
        Assert.Contains("3 waiting", Words(Row(page, "translate-retry")));
        Assert.Equal(["Translations, 30 days", "Its pages"], Panels(page, "aside"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-006")]
    [Trait("Verifies", "ADMIN-007")]
    public void AtItsSideItSaysWhatItHangsOnAndWhatStopsWithIt()
    {
        GivenRun(Run("crawl-piucenter", Now.AddHours(-3), RunOutcome.Crashed, error: "boom"));

        var hangs = Open("TierLists").Find(".piu-hangson");

        Assert.Equal(["/Admin/Imports", "/Admin/Boards", "/Admin/Charts", "/Admin/Site"], hangs.QuerySelectorAll("a").Select(link => link.GetAttribute("href")));
        Assert.Contains("Charts Stops without it", Words(hangs));
        Assert.Equal(["/Admin/Charts"], hangs.QuerySelectorAll("[data-condition=broken] > a").Select(link => link.GetAttribute("href")));
        Assert.Contains("Nothing else hangs on it.", Words(hangs));
        Assert.Contains("When it stops Ratings Only typed scores move a rating", Words(Open("Imports").Find(".piu-hangson")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-008")]
    public void AButtonSaysWhatItDoesWhenHowLongWhomItTellsAndWhetherItCanBeUndone()
    {
        Assert.Equal("Work the weekly highlights out again Works out every week’s highlights and records again. When their rules change. Phoenix 2 Phoenix Minutes Tells nobody Can’t be undone",
            Words(Row(Open("Boards"), "official-highlights").QuerySelector(".words")!));
        Assert.Contains("Hours Tells nobody Costs money Can’t be undone", Words(Row(Open("Players"), "translate-all")));
        Assert.Contains("A minute Posts to Discord Can’t be undone", Words(Row(Open("Events"), "update-weekly-charts")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-008")]
    public void AnAddressThatNamesAButtonMarksItAndBringsThePageThere()
    {
        var page = Open("Ratings", "?do=reprice&mix=RiseArcade");

        Assert.Equal("do-reprice", page.FindAll("[data-flash]").Single().Id);
        Assert.Equal("Re-price Rise Arcade", Words(PressOf(page, "reprice")));
        Assert.Contains(JSInterop.Invocations, call => call.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("step-charts", "do-step-charts")]
    [InlineData("clear-cache", "do-clear-cache")]
    [Trait("Verifies", "ADMIN-008")]
    public async Task OnChartsAnAddressBringsThePageToItsButtonOnceTheSongsAboveItAreThere(string button, string marked)
    {
        var songs = new TaskCompletionSource<NewPatchRecord>();
        Mediator.Setup(m => m.Send(It.IsAny<GetNewPatchQuery>(), It.IsAny<CancellationToken>())).Returns(songs.Task);

        var page = Open("Charts", $"?do={button}");
        Assert.Empty(page.FindAll("[data-flash]"));
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));

        await page.InvokeAsync(() => songs.SetResult(Patch));

        Assert.Equal(marked, page.WaitForElement("[data-flash]").Id);
        Assert.Single(JSInterop.Invocations, call => call.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));
    }

    public static TheoryData<string, string, string, object> AtOnce => new()
    {
        { "Imports", "backfill-max-combos", "Backfill max combos", new BackfillMaxCombosCommand() }, { "Imports", "backfill-stage-breaks", "Backfill stage break causes", new BackfillStageBreakCausesCommand() },
        { "Charts", "clear-cache", "Clear Cache", new ScoreTracker.Catalog.Contracts.Commands.ClearChartCacheCommand() }, { "Ratings", "reprice", "Re-price Phoenix 2 ratings", new RecalculateMixRatingsCommand(MixEnum.Phoenix2) },
        { "Ratings", "rollup-season-stats", "rollup-season-stats", new RunJobNowCommand("rollup-season-stats") }, { "TierLists", "process-pumbility-tier-list", "process-pumbility-tier-list", new RunJobNowCommand("process-pumbility-tier-list") }
    };

    [Theory]
    [MemberData(nameof(AtOnce))]
    [Trait("Verifies", "ADMIN-009")]
    [Trait("Verifies", "ADMIN-010")]
    public async Task WhatCanBePressedAgainStartsAtOnce(string part, string id, string run, object message)
    {
        var page = Open(part);

        await PressOf(page, id).ClickAsync(new MouseEventArgs());

        var press = Assert.Single(Pressed);
        Assert.Equal((run, message), (press.Button, press.Messages.Single()));
    }

    public static TheoryData<string, string, string, string, string, object> AsksFirst => new()
    {
        { "Boards", "official-highlights", "Work Phoenix 2’s weekly highlights out again?", "It can’t be undone.", "Rebuild weekly highlights, Phoenix 2", new RebuildWeeklyHighlightsCommand(MixEnum.Phoenix2) },
        { "Ratings", "season-backfill", "Count what a new season missed?", "It can’t be undone.", "Backfill seasons", new BackfillSeasonsCommand() },
        { "Players", "cycle-keys", "Make every saved PIUGAME password useless?", "Everybody types their password again at their next import. It can’t be undone.", "Cycle all credential keys", new CycleAllImportCredentialKeysCommand() },
        { "Events", "rotate-daily-step", "Run Daily Step now?", "It posts to Discord, and it can’t be undone.", "rotate-daily-step", new RunJobNowCommand("rotate-daily-step") },
        { "Players", "submit-translation-batches", "Run Send translations now?", "It costs money, under the ceiling.", "submit-translation-batches", new RunJobNowCommand("submit-translation-batches") }
    };

    [Theory]
    [MemberData(nameof(AsksFirst))]
    [Trait("Verifies", "ADMIN-009")]
    [Trait("Verifies", "ADMIN-010")]
    [Trait("Verifies", "ADMIN-014")]
    public async Task WhatCannotBeUndoneTellsSomebodyOrCostsMoneyAsksFirst(string part, string id, string question, string says, string run, object message)
    {
        var page = Open(part);
        var ask = Row(page, id).QuerySelector(".ask")!;

        Assert.Equal(ask.ParentElement!.Id, PressOf(page, id).GetAttribute("commandfor"));
        Assert.Equal((question, says, "Keep"), (Words(ask.QuerySelector("b")!), Words(ask.QuerySelector("small")!), Words(ask.QuerySelector("[data-no]")!)));
        Assert.Empty(Pressed);

        await AnswerAsync(page, id);

        var press = Assert.Single(Pressed);
        Assert.Equal((run, message), (press.Button, press.Messages.Single()));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-010")]
    public void EveryOtherButtonOpensThePageWhereItIsDone()
    {
        var opens = AdminParts.All.SelectMany(part => Open(part.Id).FindAll(".ad-row:not(.ad-job) .act > a").Select(link => (Id: link.Closest("li")!.Id![3..], Href: link.GetAttribute("href")!))).ToArray();

        Assert.Equal(
        [
            ("score-batches", "/api/admin/scoreBatches"), ("renames", "/Admin/OfficialLeaderboards"), ("missing-charts", "/Admin/OfficialLeaderboards"), ("official-finish", "/Admin/OfficialLeaderboards"), ("bulk-add", "/Admin/BulkAddCharts"),
            ("piucenter-upload", "/Admin/PiuCenter"), ("piucenter-bind", "/Admin/PiuCenter"), ("tool-approve", "/Admin/CommunityTools"), ("tool-ban", "/Admin/CommunityTools"), ("comments", "/Admin/Comments"), ("translate-retry", "/Admin/Translations"),
            ("translate-all", "/Admin/Translations"), ("toggles", "/Admin/Toggles"), ("hangfire", "/hangfire")
        ], opens);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-012")]
    public async Task RePricingIsForTheMixThatIsPickedAndNamesIt()
    {
        var page = Open("Ratings");
        Assert.Equal("Re-price Phoenix 2", Words(PressOf(page, "reprice")));

        var mixes = page.FindComponent<Segmented<MixEnum>>();
        await mixes.InvokeAsync(() => mixes.Instance.ValueChanged.InvokeAsync(MixEnum.Rise));
        await PressOf(page, "reprice").ClickAsync(new MouseEventArgs());

        Assert.Equal("Re-price Rise", Words(PressOf(page, "reprice")));
        Assert.Equal(("Re-price Rise ratings", new RecalculateMixRatingsCommand(MixEnum.Rise)), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task APressSaysThatItRunsThenHowItEndedAndItsButtonIsOffMeanwhile()
    {
        var page = Open("Charts");
        await PressOf(page, "clear-cache").ClickAsync(new MouseEventArgs());

        Assert.Equal("true", PressOf(page, "clear-cache").GetAttribute("aria-busy"));
        Assert.Contains("Running, · usually at once You can leave. /Admin says what became of it.", Words(Row(page, "clear-cache")));
        await PressOf(page, "clear-cache").ClickAsync(new MouseEventArgs());
        Assert.Single(Pressed);

        await HearAsync(Run("Clear Cache", Now.AddSeconds(2), kind: RunKind.Press, seconds: 2, id: PressedRun));

        Assert.Null(PressOf(page, "clear-cache").GetAttribute("aria-busy"));
        Assert.Contains("Finished 10:00 AM, after 2 s", Words(Row(page, "clear-cache")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task AnEndThatIsHeardBeforeThePressIsAnsweredLeavesNothingRunning()
    {
        Mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.Operations.Contracts.Commands.PressCommand>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await HearAsync(Run("Clear Cache", Now, kind: RunKind.Press, seconds: 0.2, id: PressedRun));
            return PressedRun;
        });
        var page = Open("Charts");

        await PressOf(page, "clear-cache").ClickAsync(new MouseEventArgs());

        Assert.DoesNotContain("Running", Words(Row(page, "clear-cache")));
        Assert.Contains("Finished 10:00 AM", Words(Row(page, "clear-cache")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task APressThatCrashedSaysWhyShowsTheErrorAndCanBePressedAgainAndStays()
    {
        var chart = Guid.NewGuid();
        KnownCharts = new HashSet<Guid> { chart };
        GivenRun(Run("Re-price Phoenix 2 ratings", Now.AddHours(-1), RunOutcome.Crashed, RunKind.Press, $"The given key '{chart}' was not present in the dictionary.", 30));

        var line = Row(Open("Ratings"), "reprice").QuerySelector(".piu-workrun")!;

        Assert.Equal("alert", line.QuerySelector("[role]")!.GetAttribute("role"));
        Assert.Contains("Crashed 9:00 AM, after 30 s A chart it didn’t know.", Words(line));
        Assert.Contains($"System.Collections.Generic.KeyNotFoundException: The given key '{chart}' was not present in the dictionary.", line.QuerySelector("pre")!.TextContent);
        Assert.Equal("Press it again", Words(line.QuerySelectorAll(".piu-actions button").Single()));
        Assert.Empty(line.QuerySelectorAll(".piu-iconbtn"));

        await line.QuerySelector(".piu-actions button")!.ClickAsync(new MouseEventArgs());
        Assert.Equal("Re-price Phoenix 2 ratings", Assert.Single(Pressed).Button);
    }

    public static TheoryData<string, string, string, string, object> AskAgain => new()
    {
        { "Boards", "official-highlights", "Rebuild weekly highlights, Phoenix", "Work Phoenix’s weekly highlights out again?", new RebuildWeeklyHighlightsCommand(MixEnum.Phoenix) },
        { "Events", "rotate-daily-step", "rotate-daily-step", "Run Daily Step now?", new RunJobNowCommand("rotate-daily-step") }
    };

    [Theory]
    [MemberData(nameof(AskAgain))]
    [Trait("Verifies", "ADMIN-009")]
    [Trait("Verifies", "ADMIN-011")]
    [Trait("Verifies", "ADMIN-012")]
    public async Task APressThatCrashedAsksAgainWithAQuestionOfItsOwnThatNamesItsMix(string part, string id, string run, string question, object message)
    {
        GivenRun(Run(run, Now.AddHours(-1), RunOutcome.Crashed, RunKind.Press, ATimeout, 30));
        var page = Open(part);

        var line = Row(page, id).QuerySelector(".piu-workrun")!;
        var (again, ask) = (line.QuerySelector(".piu-actions > button")!, line.QuerySelector(".ask")!);
        Assert.Equal(("Press it again", question), (Words(again), Words(ask.QuerySelector("b")!)));
        Assert.Equal(ask.ParentElement!.Id, again.GetAttribute("commandfor"));
        var ids = page.FindAll("[id]").Select(each => each.Id).ToArray();
        Assert.Equal(ids.Distinct(), ids);

        await line.QuerySelector("[data-yes]")!.ClickAsync(new MouseEventArgs());
        Assert.Equal((run, message), (Assert.Single(Pressed).Button, Pressed[0].Messages.Single()));
    }

    [Theory]
    [InlineData("Boards", "official-finish", "Finish run", "/Admin/OfficialLeaderboards")]
    [InlineData("Charts", "piucenter-upload", "Upload PIU Center Snapshot", "/Admin/PiuCenter")]
    [InlineData("Boards", "official-highlights", "Rebuild weekly highlights", "/Admin/Boards?do=official-highlights")]
    [Trait("Verifies", "ADMIN-011")]
    public void APressThatNeedsSomethingPickedFirstLeadsToWhereItIsPressed(string part, string id, string run, string href)
    {
        GivenRun(Run(run, Now.AddHours(-1), RunOutcome.Crashed, RunKind.Press, ATimeout, 30));

        var again = Row(Open(part), id).QuerySelector(".piu-workrun .piu-actions")!;

        Assert.Equal(("Press it again", href), (Words(again), again.QuerySelector("a")!.GetAttribute("href")));
        Assert.Empty(again.QuerySelectorAll("button"));
    }

    [Theory]
    [InlineData(-10, -5, 0)]
    [InlineData(-10, -60, 1)]
    [Trait("Verifies", "ADMIN-011")]
    public void ACrashWrittenDownBeforeAPressWasNamedAfterItsMixIsOverOnceEveryMixHasRunWellSince(int phoenix2MinutesAgo, int phoenixMinutesAgo, int lines)
    {
        GivenRun(Run("Rebuild weekly highlights", Now.AddMinutes(-30), RunOutcome.Crashed, RunKind.Press, ATimeout, 30));
        foreach (var (mix, minutes) in new[] { ("Phoenix 2", phoenix2MinutesAgo), ("Phoenix", phoenixMinutesAgo) }) GivenRun(Run($"Rebuild weekly highlights, {mix}", Now.AddMinutes(minutes), kind: RunKind.Press), isHidden: true);

        var page = Open("Boards");

        Assert.Equal(lines, page.FindAll(".ad-news > li").Count);
        Assert.Equal(lines, Row(page, "official-highlights").QuerySelectorAll(".piu-workrun").Length);
        Assert.Equal(lines > 0, News.AtAGlance().Parts.Single(each => each.Name == "Official boards").Condition == Condition.Broken);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    [Trait("Verifies", "ADMIN-012")]
    public async Task EveryMixThatWasPressedHasItsOwnLineWhicheverIsPicked()
    {
        GivenRun(Run("Re-price Rise ratings", Now, kind: RunKind.Press) with { BeganAt = Now.AddMinutes(-2), EndedAt = null, Outcome = null, Longest = null });
        GivenRun(Run("Re-price Rise Arcade ratings", Now.AddHours(-1), RunOutcome.Crashed, RunKind.Press, ATimeout, 30));
        var finished = GivenRun(Run("Re-price Phoenix ratings", Now.AddHours(-2), kind: RunKind.Press, seconds: 780));

        var page = Open("Ratings");
        var lines = Row(page, "reprice").QuerySelectorAll(".piu-workrun").ToArray();

        Assert.Equal(["Re-price Rise ratings Running, · usually minutes, 13 for Phoenix", "Re-price Rise Arcade ratings Crashed 9:00 AM, after 30 s", "Re-price Phoenix ratings Finished 8:00 AM, after 13 min"], lines.Select(line => Words(line.QuerySelector("[role]:not(svg):not([role=timer])")!)));
        Assert.Equal((null, "Re-price Phoenix 2"), (PressOf(page, "reprice").GetAttribute("aria-busy"), Words(PressOf(page, "reprice"))));
        Assert.Contains(ATimeout, lines[1].QuerySelector("pre")!.TextContent);

        await lines[2].QuerySelector(".piu-iconbtn")!.ClickAsync(new MouseEventArgs());
        Mediator.Verify(m => m.Send(new ScoreTracker.Operations.Contracts.Commands.HideRunCommand(finished.Id), It.IsAny<CancellationToken>()), Times.Once);
        await Row(page, "reprice").QuerySelectorAll(".piu-workrun")[1].QuerySelector(".piu-actions button")!.ClickAsync(new MouseEventArgs());
        Assert.Equal(("Re-price Rise Arcade ratings", new RecalculateMixRatingsCommand(MixEnum.RiseArcade)), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
    }

    [Theory]
    [InlineData("Charts", "clear-cache")]
    [InlineData("Ratings", "rollup-season-stats")]
    [Trait("Verifies", "ADMIN-011")]
    public async Task ASecondPressWhileTheFirstIsBeingSentStartsNothingAndOneThatCouldNotBeSentCanBePressedAgain(string part, string id)
    {
        var (sent, sending) = (0, new TaskCompletionSource<Guid>());
        Mediator.Setup(m => m.Send(It.IsAny<ScoreTracker.Operations.Contracts.Commands.PressCommand>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            sent++;
            return sending.Task;
        });
        var page = Open(part);

        var (first, second) = (PressOf(page, id).ClickAsync(new MouseEventArgs()), PressOf(page, id).ClickAsync(new MouseEventArgs()));
        Assert.Equal((1, "true"), (sent, PressOf(page, id).GetAttribute("aria-busy")));

        sending.SetException(new InvalidOperationException("boom"));
        await Task.WhenAll(first, second);
        Assert.Null(PressOf(page, id).GetAttribute("aria-busy"));
        await PressOf(page, id).ClickAsync(new MouseEventArgs());
        Assert.Equal(2, sent);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-013")]
    public void AOneTimeButtonStaysAfterACrashAndGoesOnceItHasFinished()
    {
        GivenRun(Run("Backfill max combos", Now.AddDays(-1), kind: RunKind.Press), isHidden: true);
        GivenRun(Run("Backfill stage break causes", Now.AddDays(-1), RunOutcome.Crashed, RunKind.Press, ATimeout));

        var page = Open("Imports");

        Assert.Equal(["One last press, then it’s gone", "By hand", "By itself"], Panels(page, ".ad-two > div"));
        Assert.Empty(page.FindAll("#do-backfill-max-combos"));
        Assert.Equal("Press it", Words(PressOf(page, "backfill-stage-breaks")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-013")]
    public void AOneTimeButtonThatJustWorkedSaysThatItIsGoneUntilThatIsHidden()
    {
        GivenRun(Run("Backfill max combos", Now.AddHours(-1), kind: RunKind.Press, seconds: 900));
        GivenRun(Run("Backfill stage break causes", Now.AddDays(-1), kind: RunKind.Press), isHidden: true);

        var page = Open("Imports");

        Assert.Empty(Row(page, "backfill-max-combos").QuerySelectorAll(".act"));
        Assert.Contains("Finished 9:00 AM, after 15 min That was the last press. The button is gone for good.", Words(Row(page, "backfill-max-combos")));
        Assert.Empty(page.FindAll("#do-backfill-stage-breaks"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-017")]
    public void AJobSaysHowItLastEndedWhenItRunsAndShowsItsLastRuns()
    {
        GivenRun(Run("process-scores-tier-list", Now.AddHours(-8), RunOutcome.Crashed, error: ATimeout));
        GivenRun(Run("process-pass-tier-list", Now.AddHours(-5), seconds: 212));
        History = [.. Enumerable.Range(0, 30).Select(i => new PastRunRecord("process-pass-tier-list", Now.AddDays(i - 30), Now.AddDays(i - 30).AddMinutes(3), i is 4 or 9))];

        var page = Open("TierLists");

        Assert.Equal("Pass tier lists Rebuilds the Pass and PG tier lists on four mixes. Finished 5:00 AM after 4 min Every day at 4:30 AM 2 of 30 crashed Run now", Words(Row(page, "process-pass-tier-list")));
        Assert.Equal(2, Row(page, "process-pass-tier-list").QuerySelectorAll(".ad-bars i[data-broke]").Length);
        Assert.Contains("Crashed 2:00 AM The database took longer than 30 s", Words(Row(page, "process-scores-tier-list")));
        Assert.Contains("Hasn’t run yet", Words(Row(page, "recalculate-chart-similarity")));
        Assert.Equal("/Admin/TierLists/process-pass-tier-list", Row(page, "process-pass-tier-list").QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-017")]
    public void AJobThatRunsAllTheTimeShowsItsDaysAndTheLongestOfTheLatest()
    {
        var today = new DateOnly(2026, 12, 24);
        GivenRun(Run("retry-webhook-deliveries", Now.AddMinutes(-3)) with { Times = 180, BeganAt = Now.AddHours(-15), Longest = TimeSpan.FromSeconds(7) });
        Days = new RunDaysRecord(today.AddDays(-2), [new RunDayRecord("retry-webhook-deliveries", today, 0), new RunDayRecord("retry-webhook-deliveries", today.AddDays(-1), 2), new RunDayRecord("retry-webhook-deliveries", today.AddDays(-2), 0), new RunDayRecord("check-discord-gateway", today, 1)]);

        var row = Row(Open("Tools"), "retry-webhook-deliveries");

        Assert.Contains("Finished 9:57 AM after 7 s", Words(row));
        Assert.Contains("Every 5 minutes 1 of 3 days with a crash", Words(row));
        Assert.Equal([false, true, false], row.QuerySelectorAll(".ad-bars i").Select(bar => bar.HasAttribute("data-broke")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-019")]
    [Trait("Verifies", "SEARCH-028")]
    public void TheSiteHasTheWallOfEveryJobTheFeaturesThatAreNotLiveAndTheSearches()
    {
        Clock = new DateTimeOffset(2027, 1, 20, 12, 0, 0, TimeSpan.Zero);
        Telemetry = Measured(at: Clock);
        var first = new DateOnly(2027, 1, 10);
        GivenRun(Run("rollup-season-stats", Clock.AddHours(-1), RunOutcome.Crashed, error: ATimeout));
        Days = new RunDaysRecord(first, [new RunDayRecord("rollup-season-stats", first, 0), new RunDayRecord("rollup-season-stats", first.AddDays(10), 1)]);
        Starts = [new SiteStartRecord(Clock.AddHours(-2), "b", true), new SiteStartRecord(Clock.AddHours(-3), "a", false)];
        Features = [new FeatureToggleRecord(FeatureToggle.Leaderboards, FeatureState.Live, Clock), new FeatureToggleRecord(FeatureToggle.CommunityToolsPages, FeatureState.SemiDark, new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero))];

        var page = Open("Site");

        Assert.Equal(AdminParts.All.SelectMany(part => part.Jobs.Select(job => $"{part.Href}/{job.Id}")), page.FindAll(".piu-daywall a").Select(row => row.GetAttribute("href")));
        Assert.Contains("Runs are written down since 10 January", page.Find(".piu-panel .note").TextContent);
        var days = page.Find(".piu-daywall a[href$=rollup-season-stats]").QuerySelectorAll(".days > i").Select(day => day.GetAttribute("data-is")).ToArray();
        Assert.All(days[..19], day => Assert.Equal("unknown", day));
        Assert.Equal(("ran", "none", "broke"), (days[19], days[20], days[29]));
        Assert.Equal("2 today", Words(page.FindAll(".amounts .last")[1]));
        Assert.Equal(["Community Tools pages since 27 December Semi-Dark"], page.FindAll(".ad-rows > li").Select(Words));
        Assert.Equal(["Phones 412 57 23", "Desktops 98 11 4"], page.FindAll("aside table[aria-label='Searches, 30 days'] tbody tr").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-023")]
    public void EachPartShowsItsOwnNumbers()
    {
        var day = new DateOnly(2026, 12, 24);
        Imports = [new ImportDayRecord(day.AddDays(-1), 20, 0, 0, 1), new ImportDayRecord(day, 31, 6, 1, 0)];
        Boards = Boards with { LastRead = new BoardsReadRecord(new DateTimeOffset(2026, 12, 20, 16, 30, 0, TimeSpan.Zero), null, true) };
        Seasons = [Season("Summer 2026", 2026, 3, Now), Season("Fall 2026", 2026, 4)];
        Translations = new(1, 3, 0.26m, 30m, new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero));

        Assert.Equal(["31 finished today", "6 failed on PIUGAME", "1 wrong password", "0 failed on the site"], Open("Imports").FindAll(".ad-key > li").Select(Words));
        Assert.Equal(["Last Sunday, 11:30 AM Failed", "Next Sunday at 11:30 AM"], Open("Boards").FindAll(".ad-rows > li").Select(Words));
        Assert.Equal(["Fall 2026 1 October to 31 December Running", "Summer 2026 1 July to 30 September Sealed"], Open("Ratings").FindAll(".ad-rows > li").Select(Words));
        Assert.Contains("$0.26 of $30", Words(Open("Players").Find("aside")));
        Assert.Contains("Last sent 4:00 AM Waiting 1 now, 3 failed", Words(Open("Players").Find("aside")));
    }

    public static TheoryData<string, string?, string?> TheNewSeason => new()
    {
        { "2026-12-29T12:00", null, null },
        { "2026-12-30T12:00", "After 6:15 AM Friday", "Fall 2026 ends Friday at 12:00 AM, and the next season opens Friday at 6:15 AM. Scores imported in between count for neither." },
        { "2027-01-01T06:00", "After 6:15 AM today", "Fall 2026 ended 12:00 AM, and the next season opens today at 6:15 AM. Scores imported in between count for neither." }
    };

    [Theory]
    [MemberData(nameof(TheNewSeason))]
    [Trait("Verifies", "ADMIN-005")]
    public void ASeasonThatIsAboutToEndSaysThatAPressIsComing(string now, string? due, string? why)
    {
        Clock = DateTimeOffset.Parse($"{now}Z");
        Seasons = [Season("Fall 2026", 2026, 4)];
        GivenRun(Run("Backfill seasons", new DateTimeOffset(2026, 10, 2, 12, 0, 0, TimeSpan.Zero), kind: RunKind.Press), isHidden: true);

        var row = Row(Open("Ratings"), "season-backfill");

        Assert.Equal(due, row.QuerySelector(".piu-tag")?.TextContent);
        Assert.Equal(why != null, row.QuerySelectorAll(".words > p").Any(words => words.TextContent == why));
    }

    [Theory]
    [InlineData("2026-10-02T12:00", RunOutcome.Finished, true)]
    [InlineData("2027-01-01T13:00", RunOutcome.Crashed, true)]
    [InlineData("2027-01-01T13:00", RunOutcome.Finished, false)]
    [Trait("Verifies", "ADMIN-005")]
    public void ASeasonThatOpenedWaitsUntilAPressThatBeganAfterwardsHasFinished(string pressed, RunOutcome how, bool waits)
    {
        Clock = new DateTimeOffset(2027, 1, 1, 17, 0, 0, TimeSpan.Zero);
        Seasons = [Season("Winter 2027", 2027, 1), Season("Fall 2026", 2026, 4, Clock.AddHours(-6))];
        GivenRun(Run("Backfill seasons", DateTimeOffset.Parse($"{pressed}Z"), how, RunKind.Press, how == RunOutcome.Crashed ? "boom" : null));

        Assert.Equal(waits, Row(Open("Ratings"), "season-backfill").QuerySelector(".piu-tag") != null);
    }
}
