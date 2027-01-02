using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Operations.Contracts;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class TroubleRulesTests
{
    private const string ATimeout = "Execution Timeout Expired.  The timeout period elapsed prior to completion of the operation.";

    private static readonly DateTimeOffset Now = new(2027, 1, 12, 15, 20, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ThisHour = new(2027, 1, 12, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2027, 1, 12);

    private static TelemetryRecord Telemetry(IEnumerable<SiteHourRecord>? hours = null, IEnumerable<ServerHourRecord>? servers = null, IEnumerable<DateTimeOffset>? outOfMemory = null) =>
        new((hours ?? []).ToArray(), (servers ?? []).ToArray(), (outOfMemory ?? []).ToArray(), [], [], []);

    private static SiteHourRecord Hour(int ago, int timeouts = 0, double slowest = .4, double failed = 0) => new(ThisHour.AddHours(-ago), timeouts, TimeSpan.FromSeconds(slowest), failed, 20, 2);

    private static ServerHourRecord PiuGame(int ago, int calls, int failed, double slowest, RemoteServer server = RemoteServer.PiuGame) => new(server, ThisHour.AddHours(-ago), calls, failed, TimeSpan.FromSeconds(slowest));

    private static LastRunRecord Crash(string name, TimeSpan ago, string message = ATimeout, RunOutcome outcome = RunOutcome.Crashed) => new(new RunRecord(Guid.NewGuid(), name, RunKind.Job, Now - ago, Now - ago, outcome, 1,
        TimeSpan.FromSeconds(30), outcome == RunOutcome.CutShort ? [] : [new RunErrorRecord(Now - ago, "ScoreTracker.Example", TimeSpan.FromSeconds(30), "Microsoft.Data.SqlClient.SqlException", message, "", false)], 0, 0), 1, Now - ago, false);

    private static IReadOnlyList<Trouble> Of(TelemetryRecord? telemetry, params LastRunRecord[] broken) => TroubleRules.Weigh(Now, telemetry, broken, [], []).Troubles;

    private static ToolLossRecord Tool(Func<DateOnly, (int Sent, int Lost)> day, string name = "Example Tracker") =>
        new(Guid.Parse("11111111-1111-4111-8111-111111111111"), name, Enumerable.Range(-13, 14).Select(Today.AddDays).Select(each => new LossDayRecord(each, day(each).Sent, day(each).Lost)).ToArray());

    private static HealthRecord Weigh(ToolLossRecord tool, params PutAwayRecord[] putAway) => TroubleRules.Weigh(Now, null, [], [tool], putAway);

    private static PutAwayRecord PutAway(ToolLossRecord tool, double amount, int daysAgo = 2) => new(tool.Key, Now.AddDays(-daysAgo), amount);

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(0, true)]
    [InlineData(179, true)]
    [InlineData(180, false)]
    public void AnOutOfMemoryErrorIsTroubleForThreeHours(int minutesAgo, bool isTrouble)
    {
        Assert.Equal(isTrouble, Of(Telemetry([Hour(0)], outOfMemory: [Now.AddMinutes(-minutesAgo)])).OfType<OutOfMemory>().Any(each => each.IsRed));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void ItHasBeenOutOfMemorySinceTheFirstErrorThatHasAnotherWithinThreeHours()
    {
        var memory = Of(Telemetry([Hour(0, failed: .01, slowest: 2), Hour(1, failed: .02, slowest: 5.4), Hour(2, failed: .5, slowest: 30)], outOfMemory: [Now.AddHours(-9), Now.AddHours(-4), Now.AddHours(-2), Now.AddMinutes(-1)])).OfType<OutOfMemory>().Single();

        Assert.Equal(new OutOfMemory(Now.AddHours(-4), TimeSpan.FromSeconds(5.4), .02), memory);
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(4, 0, null)]
    [InlineData(5, 0, false)]
    [InlineData(5, 2, false)]
    [InlineData(5, 3, null)]
    [InlineData(9, 1, false)]
    [InlineData(10, 1, true)]
    public void TheDatabaseIsTooSlowFromFiveTimeoutsInOneOfTheLastTwoHoursAndRedFromTen(int timeouts, int hoursAgo, bool? isRed)
    {
        Assert.Equal(isRed, Of(Telemetry([Hour(hoursAgo, timeouts)])).OfType<SlowDatabase>().SingleOrDefault()?.IsRed);
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(23.9, ATimeout, true)]
    [InlineData(24, ATimeout, false)]
    [InlineData(1, "A chart was not there", false)]
    public void ACrashOnATimeoutIsTheDatabasesForADayAndTroubleOfItsOwnAfterThat(double hoursAgo, string message, bool isTheDatabases)
    {
        var crash = Crash("rollup-season-stats", TimeSpan.FromHours(hoursAgo), message);

        var trouble = Assert.Single(Of(Telemetry([Hour(0)]), crash));

        Assert.True(trouble.IsRed);
        Assert.Equal(isTheDatabases, trouble is SlowDatabase);
        Assert.Same(crash, trouble is SlowDatabase slow ? slow.Crashes.Single() : Assert.IsType<CrashedWork>(trouble).Last);
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData("Microsoft.Data.SqlClient.SqlException", ATimeout, "", true)]
    [InlineData("Microsoft.EntityFrameworkCore.DbUpdateException", "It couldn't be saved.", "---> Microsoft.Data.SqlClient.SqlException (0x80131904): " + ATimeout + "\n   at Example()", true)]
    [InlineData("System.FormatException", "The song " + ATimeout, "at Example()", false)]
    [InlineData("System.Exception", "It couldn't be read.", "---> System.FormatException: The song " + ATimeout, false)]
    public void OnlyTheDatabasesOwnTimeoutMakesACrashTheDatabases(string kind, string message, string where, bool isTheDatabases)
    {
        var crash = Crash("rollup-season-stats", TimeSpan.FromHours(1));
        crash = crash with { Run = crash.Run with { Errors = [crash.Run.Errors[0] with { Kind = kind, Message = message, Where = where }] } };

        Assert.Equal(isTheDatabases, crash.Run.CrashedOnTheDatabase);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    [Trait("Verifies", "HEALTH-004")]
    public void WithoutTelemetryACrashOnTheDatabaseIsStillTheDatabases()
    {
        var slow = Assert.IsType<SlowDatabase>(Assert.Single(Of(null, Crash("rollup-season-stats", TimeSpan.FromHours(1)))));

        Assert.Equal((true, null, 0), (slow.IsRed, slow.WorstHour, slow.TimeoutsInADay));
        Assert.Empty(Of(null));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(40, 4, 10, true)]
    [InlineData(30, 3, 10, false)]
    [InlineData(41, 4, 10, false)]
    [InlineData(40, 4, 9.99, false)]
    public void PiuGameIsSilentWhenFourCallsAndOneInTenFailAndSlowOnesWaitTenSeconds(int calls, int failed, double slowest, bool isSilent)
    {
        Assert.Equal(isSilent, Of(Telemetry([Hour(0)], [PiuGame(0, calls, failed, slowest)])).OfType<SilentPiuGame>().Any(each => each.IsRed));
    }

    private static bool[] EveryFourthFails(int calls) => Enumerable.Range(1, calls).Select(call => call % 4 == 0).ToArray();

    private static bool[] TheLastQuarterFails(int calls) => Enumerable.Range(0, calls).Select(call => call >= calls - calls / 4).ToArray();

    private static SilentPiuGame? AtMinute(int minute, IReadOnlyList<bool[]> hours)
    {
        var (running, soFar) = (minute / 60, minute % 60);
        var servers = hours.Take(running + 1).Select((calls, hour) => hour < running ? calls : calls[..(calls.Length * soFar / 60)])
            .Select((calls, hour) => new ServerHourRecord(RemoteServer.PiuGame, ThisHour.AddHours(hour), calls.Length, calls.Count(failed => failed), TimeSpan.FromSeconds(calls.Any(failed => failed) ? 30 : 1)));
        return TroubleRules.Weigh(ThisHour.AddMinutes(minute), Telemetry(Enumerable.Range(0, running + 1).Select(hour => Hour(-hour)), servers), [], [], []).Troubles.OfType<SilentPiuGame>().SingleOrDefault();
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [Trait("Verifies", "HEALTH-006")]
    [InlineData(46, 46)]
    [InlineData(46, 239)]
    [InlineData(46, 9, 5, 3, 0, 7, 16, 46)]
    public void AnOutageThatGoesOnReadsAsFineInNoMinuteWhicheverCallsFailFirst(params int[] callsByTheHour)
    {
        foreach (var fails in new[] { EveryFourthFails, TheLastQuarterFails })
        {
            var hours = callsByTheHour.Select(fails).ToArray();

            Assert.All(Enumerable.Range(60, 60 * (hours.Length - 1)), minute => Assert.Equal(ThisHour, AtMinute(minute, hours)?.Since));
        }
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(46)]
    [InlineData(4)]
    public void AnOutageThatIsOverStandsUntilAWholeHourWasFine(int calls)
    {
        var hours = new[] { EveryFourthFails(46), new bool[calls], [] };

        Assert.All(Enumerable.Range(60, 60), minute => Assert.NotNull(AtMinute(minute, hours)));
        Assert.Null(AtMinute(120, hours));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void AnHourTheTelemetryHasNotSeenTheEndOfEndsNoOutage()
    {
        var askedEarlyInTheHour = Telemetry([Hour(0), Hour(1)], [PiuGame(0, 7, 0, 1), PiuGame(1, 40, 20, 30)]);

        Assert.Equal([new SilentPiuGame(ThisHour.AddHours(-1), .5, TimeSpan.FromSeconds(30))], TroubleRules.Weigh(ThisHour.AddMinutes(65), askedEarlyInTheHour, [], [], []).Troubles);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void HoursWithFewerThanFourFailedCallsBeginNoOutage() => Assert.Empty(Of(Telemetry([Hour(0)], [PiuGame(0, 3, 3, 30), PiuGame(1, 9, 3, 30), PiuGame(2, 9, 3, 30)])));

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(RemoteServer.PiuGamePhoenix)]
    [InlineData(RemoteServer.AmPass)]
    [InlineData(RemoteServer.Discord)]
    public void NobodyElsesServerIsTrouble(RemoteServer server) => Assert.Empty(Of(Telemetry([Hour(0)], [PiuGame(0, 40, 40, 30, server)])));

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void ACrashIsRedAndSoIsWhatARestartCutShortTheLatestFirst()
    {
        var all = Of(Telemetry([Hour(0)]), Crash("load-step-chart-release", TimeSpan.FromDays(3), "boom"), Crash("roll-season", TimeSpan.FromHours(1), outcome: RunOutcome.CutShort));

        Assert.Equal([("roll-season", true), ("load-step-chart-release", true)], all.Cast<CrashedWork>().Select(each => (each.Last.Run.Name, each.IsRed)));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(5, 1, true)]
    [InlineData(4.999, 1, false)]
    [InlineData(5, 2, false)]
    public void PagesAreSlowFromFiveSecondsInTheLastHour(double seconds, int hoursAgo, bool isTrouble)
    {
        var telemetry = Telemetry([Hour(0), Hour(hoursAgo, slowest: seconds)]);

        Assert.Equal(isTrouble, Of(telemetry).OfType<SlowPages>().Any(each => !each.IsRed));
        Assert.IsType<CrashedWork>(Assert.Single(Of(telemetry, Crash("roll-season", TimeSpan.FromHours(1), "boom"))));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-004")]
    [InlineData(20, 5, true)]
    [InlineData(19, 19, false)]
    [InlineData(100, 24, false)]
    public void AToolLosesFromAQuarterOfTwentyDeliveriesInSevenDays(int sent, int lost, bool isTrouble)
    {
        var tool = Tool(day => day == Today.AddDays(-6) ? (sent, lost) : day == Today.AddDays(-7) ? (500, 500) : (0, 0));

        var losing = Weigh(tool).Troubles.OfType<LosingTool>().SingleOrDefault();

        Assert.Equal((isTrouble, false), (losing != null, losing?.IsRed ?? false));
        if (isTrouble) Assert.Equal((double)lost / sent, losing!.Share);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void TroublesStandInTheOrderOfTheTable()
    {
        var telemetry = Telemetry([Hour(0, 12)], [PiuGame(0, 40, 20, 30)], [Now]);

        var all = TroubleRules.Weigh(Now, telemetry, [Crash("roll-season", TimeSpan.FromHours(1), "boom")], [Tool(_ => (10, 9))], []).Troubles;

        Assert.Equal([typeof(OutOfMemory), typeof(SlowDatabase), typeof(SilentPiuGame), typeof(CrashedWork), typeof(LosingTool)], all.Select(each => each.GetType()));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-011")]
    [InlineData(49, true)]
    [InlineData(50, false)]
    public void WhatIsPutAwayComesBackWhenATenthMoreIsLost(int lost, bool staysAway)
    {
        var tool = Tool(_ => (100, lost));

        var health = Weigh(tool, PutAway(tool, .4));

        Assert.Equal(staysAway ? (0, 1, 0) : (1, 0, 1), (health.Troubles.Count, health.PutAway.Count, health.NoLongerPutAway.Count));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-011")]
    [InlineData(-4, -3, false)]
    [InlineData(-4, -4, true)]
    public void ItComesBackOnceItWasFineForADay(int firstFineDay, int lastFineDay, bool staysAway)
    {
        var tool = Tool(day => day >= Today.AddDays(firstFineDay) && day <= Today.AddDays(lastFineDay) ? (1000, 0) : day > Today.AddDays(lastFineDay) ? (1000, 900) : (20, 20));

        var health = Weigh(tool, PutAway(tool, .99, 5));

        Assert.Equal(staysAway ? (0, 1) : (1, 0), (health.Troubles.Count, health.PutAway.Count));
        Assert.Equal(staysAway ? [] : [tool.Key], health.NoLongerPutAway);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-011")]
    public void WhatWasPutAwayForSomethingElseIsLeftAlone()
    {
        var tool = Tool(_ => (100, 50));

        var health = Weigh(tool, new PutAwayRecord("issue:example", Now, 1));

        Assert.Equal((1, 0, 0), (health.Troubles.Count, health.PutAway.Count, health.NoLongerPutAway.Count));
    }
}
