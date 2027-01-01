using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Operations.Domain;
using ScoreTracker.Operations.Wiring;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApprovalTests.Telemetry;

public sealed class DecemberTests
{
    private const string ATimeout = "Execution Timeout Expired.  The timeout period elapsed prior to completion of the operation.";

    private static readonly string Recorded = Path.Combine(AppContext.BaseDirectory, "ApprovalTests", "Telemetry", "Fixtures");

    private static DateTimeOffset December(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.Zero);

    private static async Task<TelemetryRecord?> ReadAsync(DateTimeOffset now, string environment = "Development", string? folder = null)
    {
        var (host, user) = (new Mock<IHostEnvironment>(), new Mock<ICurrentUserAccessor>());
        host.SetupGet(h => h.EnvironmentName).Returns(environment);
        user.SetupGet(u => u.IsLoggedInAsAdmin).Returns(true);
        await using var site = new ServiceCollection().AddLogging().AddOperations()
            .Configure<TelemetryConfiguration>(telemetry => telemetry.Recorded = folder ?? Recorded)
            .AddSingleton(host.Object).AddSingleton(user.Object).AddSingleton(FakeDateTime.At(now).Object)
            .AddMediatR(mediator => mediator.RegisterServicesFromAssembly(typeof(OperationsModelContribution).Assembly)).BuildServiceProvider();
        return await site.GetRequiredService<IMediator>().Send(new GetTelemetryQuery());
    }

    private static LastRunRecord Crash(string name, DateTimeOffset at, string message = ATimeout)
    {
        var took = TimeSpan.FromSeconds(30);
        return new LastRunRecord(new RunRecord(Guid.NewGuid(), name, RunKind.Job, at - took, at, RunOutcome.Crashed, 1, took, [new RunErrorRecord(at, "ScoreTracker.Example", took, "Microsoft.Data.SqlClient.SqlException", message, "", false)], 0, 0), 1, at, false);
    }

    private static async Task<IReadOnlyList<Trouble>> TroublesAsync(DateTimeOffset now, params LastRunRecord[] broken) => TroubleRules.Weigh(now, await ReadAsync(now), broken, [], []).Troubles;

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public async Task OnThe24thTheDatabaseWasTooSlowAndWhatCrashedOnItIsNoTroubleOfItsOwn()
    {
        var all = await TroublesAsync(December(24, 15), Crash("rollup-season-stats", December(24, 10, 45)), Crash("process-account-purges", December(24, 11, 30)), Crash("Backfill max combos", December(24, 14, 57)));

        var slow = Assert.IsType<SlowDatabase>(Assert.Single(all));
        Assert.Equal((true, December(24, 14), 16, 37), (slow.IsRed, slow.WorstHour!.Hour, slow.WorstHour.Timeouts, slow.TimeoutsInADay));
        Assert.Equal(["Backfill max combos", "process-account-purges", "rollup-season-stats"], slow.Crashes.Select(crash => crash.Run.Name));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public async Task OnThe21stTheSiteWasOutOfMemoryBeforeAnythingElse()
    {
        var all = await TroublesAsync(December(21, 15, 30), Crash("process-account-purges", December(21, 11, 30)));

        var memory = Assert.IsType<OutOfMemory>(all[0]);
        Assert.Equal((December(21, 13), 5.403, 89), (memory.Since, Math.Round(memory.Slowest!.Value.TotalSeconds, 3), Math.Round(1 / memory.FailedShare)));
        Assert.Equal((true, 24), (all[1].IsRed, Assert.IsType<SlowDatabase>(all[1]).TimeoutsInADay));
        Assert.Equal(2, all.Count);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public async Task OnThe27thPiuGameDidNotAnswer()
    {
        var silent = Assert.IsType<SilentPiuGame>(Assert.Single(await TroublesAsync(December(27, 10, 50))));

        Assert.Equal((December(27, 10), 15 / 79d, 30.27), (silent.Since, silent.FailedShare, Math.Round(silent.Slowest.TotalSeconds, 2)));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public async Task OnThe31stNothingWasBrokenThoughPhoenixFailedAsEver()
    {
        var telemetry = (await ReadAsync(December(31, 12, 44)))!;

        Assert.Empty(TroubleRules.Weigh(December(31, 12, 44), telemetry, [], [], []).Troubles);
        var phoenix = telemetry.LastHours(RemoteServer.PiuGamePhoenix, December(31, 12, 44), 24);
        Assert.Equal(5, Math.Round(phoenix.Sum(hour => hour.Calls) / (double)phoenix.Sum(hour => hour.Failed)));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-007")]
    public async Task AnHourHoldsItsTimeoutsItsSpeedTheProcessorAndTheMemory()
    {
        var hour = (await ReadAsync(December(24, 15)))!.LastHours(December(24, 15), 2)[0];

        Assert.Equal((December(24, 14), 16, 691), (hour.Hour, hour.Timeouts, Math.Round(hour.Slowest!.Value.TotalMilliseconds)));
        Assert.Equal((2 / 1309d, 71, 1.0), (hour.FailedShare, Math.Round(hour.ProcessorPercent!.Value), Math.Round(hour.MemoryGigabytes!.Value, 1)));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-007")]
    public async Task TheSixSlowestPagesAreNamedTheSlowestFirst()
    {
        Assert.Equal(["/Leaderboards/Rankings", "/Leaderboards", "/Leaderboards/Challenges", "/Leaderboards/Numbers", "/Leaderboards/Numbers/Arrows", "/Player/{id}/Sessions"],
            (await ReadAsync(December(31, 12, 44)))!.SlowestPages.Select(page => page.Page));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-003")]
    [Trait("Verifies", "HEALTH-010")]
    public async Task TheApisNineMostAskedCallsHaveSharesAndOneThatAlwaysFailsIsNotAmongThem()
    {
        var api = (await ReadAsync(December(31, 12, 44)))!.Api;

        Assert.Equal(9, api.Count);
        Assert.Equal(("GET Players/GetScores", 57, 0), (api[0].Call, Math.Round(100 * api[0].Share), api[0].FailedShare));
        Assert.Equal(("GET Official/GetChartBoard", 24 / 1180d, 512), (api[2].Call, api[2].FailedShare, Math.Round(api[2].Slowest.TotalMilliseconds)));
        Assert.DoesNotContain(api, call => call.Call == "POST PhoenixScores/RecordScore");
    }

    [Fact]
    [Trait("Verifies", "HEALTH-009")]
    public async Task ATheToolsCallsAreAddedUpForEachTool()
    {
        var tools = (await ReadAsync(December(31, 12, 44)))!.Tools;

        Assert.Equal(2, tools.Count);
        Assert.Equal((Guid.Parse("00000001-aaaa-4aaa-8aaa-000000000000"), 3 / 447d, 834), (tools[0].Tool, tools[0].FailedShare, tools[0].Slowest.TotalMilliseconds));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-002")]
    [InlineData("Production", null)]
    [InlineData("Staging", null)]
    [InlineData("Development", "nowhere")]
    public async Task RecordedAnswersAreForADevelopmentMachineAndAMissingOneIsNoAnswer(string environment, string? folder) => Assert.Null(await ReadAsync(December(24, 15), environment, folder));

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task AnswersThatHoldNothingOfTheLastHourAreNoAnswer()
    {
        Assert.NotNull(await ReadAsync(December(24, 16, 59)));
        Assert.Null(await ReadAsync(December(24, 17)));
    }

    private static readonly DateTimeOffset[] CrashesThatMended =
    [
        December(27, 20, 9), December(25, 11, 52), December(25, 9, 30), December(24, 14, 57), December(24, 11, 30), December(24, 10, 45), December(23, 9, 30), December(22, 11, 30),
        December(22, 10, 45), December(21, 11, 30), December(19, 10, 45), December(18, 10, 45), December(2, 11, 30)
    ];

    private static async Task<IReadOnlyList<TransientIssue>> IssuesAsync(DateTimeOffset now)
    {
        var telemetry = await ReadAsync(December(31, 12, 44), folder: Path.Combine(Recorded, "Month"));
        return IssueRules.Gather(now, telemetry?.Logged, CrashesThatMended.Select(at => Crash("rollup-season-stats", at) with { BrokeInARow = 0 }).ToArray(), [], []).Shown;
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    [Trait("Verifies", "ISSUES-003")]
    [Trait("Verifies", "ISSUES-005")]
    public async Task OnThe31stItsSmallThingsStandInTheMocksOrderWithItsMarks()
    {
        Assert.Equal(
        [
            "New MissingSteps, 2 days, Chile", "MoreThanUsual OldFile, 10 days, Iceland", "MoreThanUsual SilentPiuGame, 12 days", "NowAndThen POST Example/Record, 14 days, Norway",
            "NowAndThen DiscordRefusal, 8 days", "NowAndThen CrashedWork, 8 days", "NowAndThen BareMixLink, 6 days, Iceland", "NowAndThen OutOfMemory, 1 days",
            "Everyday SomebodyLeft, 14 days", "Everyday SlowDatabase, 14 days", "Everyday WrongDoor, 14 days", "Everyday LatePress, 11 days", "Everyday NobodySignedIn, 11 days", "Everyday DiscordReconnect, 10 days",
            "Everyday BrokenScript, 10 days", "Rare A door without a handler was knocked on., 1 days", "Rare The third example was called off., 2 days", "Rare The fifth example was not found., 1 days"
        ], (await IssuesAsync(December(31, 12, 44))).Select(issue => $"{issue.State} {issue.Call ?? issue.Cause?.ToString() ?? issue.Errors[0].Text}, {issue.DaysSeen} days{(issue.Origin == null ? "" : $", {issue.Origin.Country}")}"));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    public async Task TheWholeMonthComesToTenCausesAndEightThatStandByThemselves()
    {
        var month = new List<TransientIssue>();
        for (var day = 1; day <= 31; day++) month.AddRange(await IssuesAsync(December(day, 23)));

        Assert.Equal(Enum.GetValues<IssueCause>().Order().Take(10), month.Where(issue => issue.Cause <= IssueCause.DiscordRefusal).Select(issue => issue.Cause!.Value).Distinct().Order());
        Assert.Equal(8, month.Where(issue => issue.Cause == null).Select(issue => issue.Key).Distinct().Count());
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    [Trait("Verifies", "ISSUES-005")]
    public async Task WorkThatCrashedOnTheBusAndCallsThatSometimesWorkAreNotAmongTheErrorsAndOneWithoutWordsHasItsKind()
    {
        var logged = (await ReadAsync(December(31, 12, 44), folder: Path.Combine(Recorded, "Month")))!.Logged!;

        Assert.DoesNotContain(logged.Errors, error => error.Place.Contains("Consume", StringComparison.Ordinal));
        Assert.Equal("System.FormatException", logged.Errors.Single(error => error.Place.EndsWith("GetUser", StringComparison.Ordinal)).Text);
        Assert.Equal(["POST Example/Record"], logged.Refused.Select(refused => refused.Call).OfType<string>());
        Assert.Equal(["personal"], logged.Refused.Single(refused => refused.Call != null).AskedBy);
    }
}
