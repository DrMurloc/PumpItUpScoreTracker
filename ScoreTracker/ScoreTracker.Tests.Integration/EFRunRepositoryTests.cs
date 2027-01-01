using Microsoft.EntityFrameworkCore;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Operations.Domain;
using ScoreTracker.Operations.Infrastructure;
using ScoreTracker.Operations.Infrastructure.Entities;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFRunRepositoryTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private const string Webhooks = "retry-webhook-deliveries";
    private const string Tiers = "process-pass-tier-list";
    private static readonly DateTimeOffset Noon = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly EFRunRepository _runs = new(fixture.DbContextFactory);

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static RunRecord Run(string name, DateTimeOffset beganAt, double? minutes = 1, RunOutcome outcome = RunOutcome.Finished, params RunErrorRecord[] errors)
    {
        var took = minutes == null ? (TimeSpan?)null : TimeSpan.FromMinutes(minutes.Value);
        return new RunRecord(Guid.NewGuid(), name, RunKind.Job, beganAt, beganAt + took, took == null ? null : outcome, 1, took, errors, 0, 0);
    }

    private static RunErrorRecord Error(string message) => new(Noon, "ScoreTracker.Step", TimeSpan.FromSeconds(33), "System.Exception", message, "at Somewhere", false);

    private async Task<RunRecord> Save(RunRecord run)
    {
        await _runs.Save(run, CancellationToken.None);
        return run;
    }

    private async Task Finish(string name, DateTimeOffset beganAt, double minutes)
    {
        var run = await Save(Run(name, beganAt, null));
        run = await Save(run with { EndedAt = beganAt.AddMinutes(minutes), Outcome = RunOutcome.Finished, Longest = TimeSpan.FromMinutes(minutes) });
        await _runs.AddToItsDay(run, CancellationToken.None);
        await _runs.AddToItsDay(run, CancellationToken.None);
    }

    private async Task<IReadOnlyList<SiteStartRecord>> StartsSinceAsync(DateTimeOffset moment) => (await new EFPutAwayRepository(fixture.DbContextFactory).GetWithStarts(moment, CancellationToken.None)).Starts;

    private Task<IReadOnlyList<RunRecord>> Of(string name, int count = 100) => _runs.GetRuns(name, count, CancellationToken.None);

    [Fact]
    [Trait("Verifies", "RUNLOG-001")]
    [Trait("Verifies", "RUNLOG-003")]
    public async Task ARunIsOneRowFromItsBeginningToItsEnd()
    {
        var open = await Save(Run(Tiers, Noon, null));
        Assert.Equivalent(open, Assert.Single(await Of(Tiers)), true);

        var ended = await Save(open with { EndedAt = Noon.AddMinutes(4), Outcome = RunOutcome.Crashed, Longest = TimeSpan.FromMinutes(4), Errors = [Error("boom"), Error("bang")], MoreCrashes = 3, MoreWentOn = 2 });

        Assert.Equivalent(ended, Assert.Single(await Of(Tiers)), true);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-005")]
    public async Task ADaysFinishedRunsAreOneLineAndACrashIsOneOfItsOwn()
    {
        var midnight = Noon.AddHours(-12);
        await Finish(Webhooks, midnight, 1);
        await Finish(Webhooks, midnight.AddHours(1), 7);
        await Save(Run(Webhooks, midnight.AddHours(2), 1, RunOutcome.Crashed, Error("boom")));
        await Finish(Webhooks, midnight.AddHours(23), 2);
        await Finish(Webhooks, midnight.AddDays(1), 1);
        await Finish("check-discord-gateway", midnight, 1);

        var lines = await Of(Webhooks);

        Assert.Equal(new (DateTimeOffset, DateTimeOffset?, int, TimeSpan?, RunOutcome?)[]
        {
            (midnight.AddDays(1), midnight.AddDays(1).AddMinutes(1), 1, TimeSpan.FromMinutes(1), RunOutcome.Finished),
            (midnight, midnight.AddHours(23).AddMinutes(2), 3, TimeSpan.FromMinutes(7), RunOutcome.Finished),
            (midnight.AddHours(2), midnight.AddHours(2).AddMinutes(1), 1, TimeSpan.FromMinutes(1), RunOutcome.Crashed)
        }, lines.Select(line => (line.BeganAt, line.EndedAt, line.Times, line.Longest, line.Outcome)));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-002")]
    [Trait("Verifies", "RUNLOG-006")]
    public async Task AStartCutsShortWhatWasOpenAndIsADeployWhenTheCodeIsAnother()
    {
        await _runs.Start(Noon.AddHours(-1), "one", CancellationToken.None);
        await Save(Run(Tiers, Noon));
        await Save(Run("recalculate-chart-similarity", Noon, null));
        await _runs.Start(Noon.AddMinutes(3), "one", CancellationToken.None);
        await _runs.Start(Noon.AddMinutes(90), "two", CancellationToken.None);

        var cut = Assert.Single(await Of("recalculate-chart-similarity"));
        Assert.Equal((Noon.AddMinutes(3), RunOutcome.CutShort, TimeSpan.FromMinutes(3)), (cut.EndedAt, cut.Outcome, cut.Longest));
        Assert.Equal(RunOutcome.Finished, Assert.Single(await Of(Tiers)).Outcome);
        Assert.Equal([new SiteStartRecord(Noon.AddMinutes(90), "two", true), new SiteStartRecord(Noon.AddMinutes(3), "one", false)], await StartsSinceAsync(Noon));
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-007")]
    public async Task WhatIsOlderIsDeletedAndNothingElse()
    {
        await Save(Run(Tiers, Noon.AddSeconds(-1)));
        var kept = await Save(Run(Tiers, Noon));
        await _runs.Start(Noon.AddSeconds(-1), "one", CancellationToken.None);
        await _runs.Start(Noon, "one", CancellationToken.None);

        await _runs.DeleteBefore(Noon, CancellationToken.None);

        Assert.Equal(kept.Id, Assert.Single(await Of(Tiers)).Id);
        Assert.Equal(Noon, Assert.Single(await StartsSinceAsync(DateTimeOffset.MinValue)).At);
    }

    [Fact]
    public async Task TheLastRunsAreTheOneOfEachNameThatEndedLastAndWhatStillRuns()
    {
        await Save(Run(Tiers, Noon.AddDays(-1)));
        var last = await Save(Run(Tiers, Noon));
        var running = await Save(Run(Tiers, Noon.AddHours(1), null));
        var other = await Save(Run("count-scores", Noon.AddDays(-5), 1, RunOutcome.Crashed));

        Assert.Equal(new[] { last.Id, running.Id, other.Id }.Order(), (await _runs.GetLast(null, CancellationToken.None)).Select(each => each.Run.Id).Order());
        Assert.Equal([running.Id, last.Id], (await Of(Tiers, 2)).Select(run => run.Id));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public async Task TheCrashesOfATimeAreThoseThatEndedInItWithTheLatestFirst()
    {
        await Save(Run(Tiers, Noon.AddDays(-8), 1, RunOutcome.Crashed));
        var crashed = await Save(Run(Tiers, Noon.AddDays(-2), 1, RunOutcome.Crashed));
        var cut = await Save(Run("rebuild-leaderboards", Noon.AddDays(-1), 1, RunOutcome.CutShort));
        await Save(Run(Tiers, Noon));

        Assert.Equal([cut.Id, crashed.Id], (await _runs.GetCrashes(Noon.AddDays(-7), null, CancellationToken.None)).Select(run => run.Id));
        Assert.Equal([crashed.Id], (await _runs.GetCrashes(Noon.AddDays(-7), Tiers, CancellationToken.None)).Select(run => run.Id));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-004")]
    public async Task TheLastRunSaysHowOftenItBrokeSinceItLastFinishedAndWhenAnyOfThemBroke()
    {
        await Save(Run(Tiers, Noon.AddDays(-9), 1, RunOutcome.Crashed));
        await Save(Run(Tiers, Noon.AddDays(-3)));
        await Save(Run(Tiers, Noon.AddDays(-2), 1, RunOutcome.CutShort));
        var crashed = await Save(Run(Tiers, Noon.AddDays(-1), 1, RunOutcome.Crashed));
        await Save(Run("count-scores", Noon.AddDays(-4), 1, RunOutcome.Crashed));
        var counted = await Save(Run("count-scores", Noon));
        var never = await Save(Run("roll-season", Noon));

        var last = (await _runs.GetLast(null, CancellationToken.None)).ToDictionary(each => each.Run.Id);

        Assert.Equal(3, last.Count);
        Assert.Equal((2, crashed.EndedAt), (last[crashed.Id].BrokeInARow, last[crashed.Id].LastBrokeAt));
        Assert.Equal((0, Noon.AddDays(-4).AddMinutes(1)), (last[counted.Id].BrokeInARow, last[counted.Id].LastBrokeAt));
        Assert.Equal((0, null), (last[never.Id].BrokeInARow, last[never.Id].LastBrokeAt));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    public async Task TheCrashesOfATimeComeWithTheLastRunsAndSayHowManyOfThemAreStillBroken()
    {
        await Save(Run(Tiers, Noon.AddDays(-31), 1, RunOutcome.Crashed));
        var mended = await Save(Run(Tiers, Noon.AddDays(-9), 1, RunOutcome.Crashed));
        await Save(Run(Tiers, Noon.AddDays(-8)));
        var cut = await Save(Run(Tiers, Noon.AddDays(-2), 1, RunOutcome.CutShort));
        var last = await Save(Run(Tiers, Noon.AddDays(-1), 1, RunOutcome.Crashed));

        var runs = await _runs.GetLast(Noon.AddDays(-30), CancellationToken.None);

        Assert.Equal([last.Id, cut.Id, mended.Id], runs.OrderByDescending(each => each.Run.EndedAt).Select(each => each.Run.Id));
        Assert.All(runs, each => Assert.Equal(2, each.BrokeInARow));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    [Trait("Verifies", "ADMIN-018")]
    public async Task OfMoreThanFiveHundredCrashesTheLatestFiveHundredAreRead()
    {
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            database.Set<RunEntity>().AddRange(Enumerable.Range(0, GetCrashesQuery.Most + 5).Select(ago => new RunEntity { Id = Guid.NewGuid(), Name = Tiers, Kind = nameof(RunKind.Job), BeganAt = Noon.AddMinutes(-ago), EndedAt = Noon.AddMinutes(-ago), Outcome = nameof(RunOutcome.Crashed), Times = 1 }));
            await database.SaveChangesAsync();
        }

        var (crashes, runs) = (await _runs.GetCrashes(Noon.AddDays(-30), Tiers, CancellationToken.None), await _runs.GetLast(Noon.AddDays(-30), CancellationToken.None));

        Assert.Equal((GetCrashesQuery.Most, GetCrashesQuery.Most), (crashes.Count, runs.Count));
        Assert.Equal(Noon.AddMinutes(1 - GetCrashesQuery.Most), crashes[^1].EndedAt);
        Assert.Equal(crashes.Select(run => run.Id).Order(), runs.Select(each => each.Run.Id).Order());
        Assert.All(runs, each => Assert.Equal(GetCrashesQuery.Most + 5, each.BrokeInARow));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-011")]
    public async Task APressThatFinishedStaysUntilItIsHiddenOrPressedAgainAlsoBehindALaterRunOfItsJob()
    {
        await Save(Run(Tiers, Noon.AddHours(-3)) with { Kind = RunKind.Press });
        var pressed = await Save(Run(Tiers, Noon.AddHours(-2)) with { Kind = RunKind.Press });
        var crashed = await Save(Run("count-scores", Noon.AddHours(-2), 1, RunOutcome.Crashed) with { Kind = RunKind.Press });
        var scheduled = new[] { await Save(Run(Tiers, Noon)), await Save(Run("count-scores", Noon)) };

        Assert.Equal(scheduled.Select(run => run.Id).Append(pressed.Id).Order(), (await _runs.GetLast(null, CancellationToken.None)).Select(each => each.Run.Id).Order());

        await _runs.Hide(pressed.Id, Noon.AddHours(1), CancellationToken.None);
        await _runs.Hide(crashed.Id, Noon.AddHours(1), CancellationToken.None);
        await _runs.Hide(scheduled[0].Id, Noon.AddHours(1), CancellationToken.None);

        var last = await _runs.GetLast(null, CancellationToken.None);
        Assert.Equal(scheduled.Select(run => run.Id).Order(), last.Select(each => each.Run.Id).Order());
        Assert.Equal([true, false], scheduled.Select(run => last.Single(each => each.Run.Id == run.Id).IsHidden));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-017")]
    public async Task TheHistoryHasTheLastRunsOfEachNameThatIsAskedForWithTheOldestFirst()
    {
        for (var day = 4; day > 0; day--) await Save(Run(Tiers, Noon.AddDays(-day), 1, day == 2 ? RunOutcome.Crashed : RunOutcome.Finished));
        await Save(Run(Tiers, Noon, null));
        await Save(Run("count-scores", Noon.AddDays(-1), 1, RunOutcome.CutShort));
        await Save(Run("roll-season", Noon));

        var history = await _runs.GetHistory([Tiers, "count-scores", "never-ran"], 3, CancellationToken.None);

        Assert.Equal([(Noon.AddDays(-3), false), (Noon.AddDays(-2), true), (Noon.AddDays(-1), false)],
            history.Where(run => run.Name == Tiers).Select(run => (run.BeganAt, run.Broke)));
        Assert.Equal([true], history.Where(run => run.Name == "count-scores").Select(run => run.Broke));
        Assert.Equal(4, history.Count);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-019")]
    public async Task ADayIsOneInUtcAndSaysHowManyOfItsRunsBroke()
    {
        var firstDay = new DateOnly(2026, 12, 29);
        await Save(Run(Tiers, Noon.AddDays(-40)));
        await Save(Run(Tiers, new DateTimeOffset(2026, 12, 29, 20, 30, 0, TimeSpan.FromHours(-5)), 1, RunOutcome.Crashed));
        await Save(Run(Tiers, new DateTimeOffset(2026, 12, 30, 23, 59, 30, TimeSpan.Zero)));
        await Save(Run(Tiers, new DateTimeOffset(2026, 12, 29, 0, 0, 0, TimeSpan.Zero)));
        await Save(Run("count-scores", Noon, 1, RunOutcome.CutShort));
        await Save(Run("roll-season", Noon, null));

        var all = await _runs.GetDays(firstDay, null, CancellationToken.None);
        var one = await _runs.GetDays(firstDay, "count-scores", CancellationToken.None);

        Assert.Equal(DateOnly.FromDateTime(Noon.AddDays(-40).UtcDateTime), all.WrittenSince);
        Assert.Equal([new RunDayRecord(Tiers, firstDay, 0), new RunDayRecord(Tiers, firstDay.AddDays(1), 1), new RunDayRecord("count-scores", firstDay.AddDays(1), 1)],
            all.Days.OrderByDescending(day => day.Name).ThenBy(day => day.Day));
        Assert.Equal([new RunDayRecord("count-scores", firstDay.AddDays(1), 1)], one.Days);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-019")]
    public async Task WithNothingWrittenDownThereIsNoFirstDay()
    {
        var days = await _runs.GetDays(new DateOnly(2026, 12, 1), null, CancellationToken.None);

        Assert.Null(days.WrittenSince);
        Assert.Empty(days.Days);
        Assert.Empty(await _runs.GetHistory([Tiers], 30, CancellationToken.None));
    }
}
