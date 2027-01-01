using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class JobPageTests : AdminTestBase
{
    private const string Pass = "process-pass-tier-list";

    private IRenderedFragment Open(string part, string job) => Open<JobPage>($"/Admin/{part}/{job}", ("Part", part), ("Job", job));

    private static RunRecord Crash(DateTimeOffset at, string error) => Run(Pass, at, RunOutcome.Crashed, error: error);

    private static string Missing(Guid key) => $"The given key '{key}' was not present in the dictionary.";

    private static string Verdict(IRenderedFragment page) => Words(page.Find(".ad-verdict > .words"));

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public void OneJobFiveCrashesTwoReasons()
    {
        var (chart, other) = (Guid.NewGuid(), Guid.NewGuid());
        KnownCharts = new HashSet<Guid> { chart, other };
        Crashes =
        [
            Crash(new DateTimeOffset(2026, 12, 24, 9, 30, 33, TimeSpan.Zero), ATimeout), Crash(new DateTimeOffset(2026, 12, 12, 9, 33, 51, TimeSpan.Zero), Missing(chart)), Crash(new DateTimeOffset(2026, 12, 11, 9, 34, 19, TimeSpan.Zero), Missing(chart)),
            Crash(new DateTimeOffset(2026, 12, 10, 9, 33, 32, TimeSpan.Zero), Missing(other)), Crash(new DateTimeOffset(2026, 12, 6, 9, 33, 48, TimeSpan.Zero), Missing(chart))
        ];
        GivenRun(Crashes[0]);

        var page = Open("TierLists", Pass);
        var reasons = page.FindAll(".ad-why").ToArray();

        Assert.Equal(["The database took longer than 30 s Once: 24 Dec, 4:30 AM.", "A chart it didn’t know 4 times: 12 Dec, 4:33 AM; 11 Dec, 4:34 AM; 10 Dec, 4:33 AM; 6 Dec, 4:33 AM."], reasons.Select(reason => Words(reason.QuerySelector(".words")!)));
        Assert.Contains(ATimeout, reasons[0].QuerySelector("pre")!.TextContent);
        Assert.Contains("2026-12-12T09:33:51Z  ScoreTracker.Example.ExampleConsumer  after 46 s", reasons[1].QuerySelector("pre")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public void OfManyReasonsTheLatestTwentyAreDrawnAndOfFiveHundredCrashesNoNumberIsSaidToBeAll()
    {
        Crashes = [.. Enumerable.Range(0, GetCrashesQuery.Most).Select(ago => Crash(Now.AddHours(-ago), $"Reason {Math.Min(ago, 24)}"))];
        GivenRun(Crashes[0]);

        var page = Open("TierLists", Pass);

        Assert.Equal(20, page.FindAll(".ad-why").Count);
        Assert.StartsWith("Reason 0 At least 1 time:", Words(page.Find(".ad-why .words")));
        Assert.Equal("And 5 more.", Words(page.Find(".ad-why ~ .ad-quiet")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public void ACrashSaysWhatItMeansForPlayersAndWhatToDo()
    {
        GivenRun(Crash(Now.AddHours(-5), ATimeout));

        Assert.Equal("Crashed 5:00 AM The database took longer than 30 s. The Pass and PG tier lists stay as they were. No page breaks. Nothing is wrong with the work itself. Run it again once the database has been quiet for an hour.",
            Verdict(Open("TierLists", Pass)));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public void AMissingKeyThatIsNoChartAndAnyOtherErrorStandByTheirOwnFirstLine()
    {
        var key = Guid.NewGuid();
        GivenRun(Crash(Now.AddHours(-5), Missing(key)));
        Assert.StartsWith($"Crashed 5:00 AM {Missing(key)}", Verdict(Open("TierLists", Pass)));

        Runs.Clear();
        GivenRun(Crash(Now.AddHours(-5), "No board\r\nwas there"));
        Assert.StartsWith("Crashed 5:00 AM No board. The Pass", Verdict(Open("TierLists", Pass)));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public void WithNoMissingKeyNobodyIsAskedForCharts()
    {
        GivenRun(Crash(Now.AddHours(-5), ATimeout));

        Open("TierLists", Pass);

        Mediator.Verify(m => m.Send(It.IsAny<ScoreTracker.Catalog.Contracts.Queries.GetKnownChartIdsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    [Trait("Verifies", "ADMIN-022")]
    [Trait("Verifies", "ADMIN-024")]
    public void ItSaysWhenItRunsRanAndRunsNextHowLongItTakesWhomItTellsAndLeadsToTheDashboard()
    {
        GivenRun(Run("rotate-daily-step", new DateTimeOffset(2026, 12, 24, 5, 0, 12, TimeSpan.Zero), seconds: 12));
        History = [.. Enumerable.Range(0, 3).Select(i => new PastRunRecord("rotate-daily-step", Now.AddDays(i - 3), Now.AddDays(i - 3).AddSeconds(10 + i), i == 1))];

        var page = Open("Events", "rotate-daily-step");

        Assert.Equal(("Daily Step", "Finished 12:00 AM After 12 s."), (Words(page.Find("h1")), Verdict(page)));
        Assert.Equal(["Runs Every day at 12:00 AM · 05:00 UTC", "Last 12:00 AM · 05:00 UTC", "Next Tomorrow at 12:00 AM · 05:00 UTC", "Takes About 12 s", "Tells Discord"], page.FindAll(".ad-rows > li").Select(Words));
        Assert.Contains("1 crashed, 2 finished", Words(page.Find(".ad-two .piu-panel")));
        Assert.Equal(["/Admin", "/Admin/Events"], page.FindAll(".ad-way a").Select(link => link.GetAttribute("href")));
        Assert.Equal("/hangfire/recurring", page.FindAll("aside a").Last().GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-017")]
    [Trait("Verifies", "ADMIN-018")]
    public async Task AJobThatWasNeverWrittenDownSaysSoAndCanBeRun()
    {
        var page = Open("Ratings", "rollup-season-stats");
        Assert.Equal("Hasn’t run yet Nothing of it is written down.", Verdict(page));
        Assert.Empty(page.FindAll(".ad-bars"));

        await page.Find(".ad-verdict .act > button").ClickAsync(new MouseEventArgs());

        Assert.Equal(("rollup-season-stats", new RunJobNowCommand("rollup-season-stats")), (Pressed.Single().Button, Pressed.Single().Messages.Single()));
        Assert.Contains("Running", Words(page.Find(".ad-verdict")));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-017")]
    public void AJobThatRunsAllTheTimeHasADayForEachOfItsBars()
    {
        var today = new DateOnly(2026, 12, 24);
        GivenRun(Run("check-discord-gateway", Now.AddMinutes(-1)));
        Days = new RunDaysRecord(today.AddDays(-1), [new RunDayRecord("check-discord-gateway", today, 0), new RunDayRecord("check-discord-gateway", today.AddDays(-1), 4)]);

        var panel = Words(Open("Discord", "check-discord-gateway").Find(".ad-two .piu-panel"));

        Assert.Equal("The last 2 days 1 with a crash, 1 without 23 Dec 24 Dec", panel);
        Mediator.Verify(m => m.Send(new GetRunDaysQuery(today.AddDays(-29), "check-discord-gateway"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public async Task ARunThatEndsWhileThePageIsOpenShowsAtOnce()
    {
        var page = Open("TierLists", Pass);

        await HearAsync(Run(Pass, Now.AddMinutes(-1)));
        Assert.StartsWith("Finished 9:59 AM", Verdict(page));

        await HearAsync(Run("count-scores", Now));
        Mediator.Verify(m => m.Send(It.IsAny<GetLastRunsQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
