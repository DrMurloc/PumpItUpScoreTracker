using Microsoft.EntityFrameworkCore;
using ScoreTracker.Operations.Contracts;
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
        Assert.Equal([new SiteStartRecord(Noon.AddMinutes(90), "two", true), new SiteStartRecord(Noon.AddMinutes(3), "one", false)],
            await _runs.GetStarts(Noon, CancellationToken.None));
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
        Assert.Equal(Noon, Assert.Single(await _runs.GetStarts(DateTimeOffset.MinValue, CancellationToken.None)).At);
    }

    [Fact]
    public async Task TheLastRunsAreTheOneOfEachNameThatEndedLastAndWhatStillRuns()
    {
        await Save(Run(Tiers, Noon.AddDays(-1)));
        var last = await Save(Run(Tiers, Noon));
        var running = await Save(Run(Tiers, Noon.AddHours(1), null));
        var other = await Save(Run("count-scores", Noon.AddDays(-5), 1, RunOutcome.Crashed));

        Assert.Equal(new[] { last.Id, running.Id, other.Id }.Order(), (await _runs.GetLast(CancellationToken.None)).Select(run => run.Id).Order());
        Assert.Equal([running.Id, last.Id], (await Of(Tiers, 2)).Select(run => run.Id));
    }

    [Fact]
    [Trait("Verifies", "NAV-018")]
    public async Task TheCrashesOfATimeAreThoseThatEndedInItWithTheLatestFirst()
    {
        await Save(Run(Tiers, Noon.AddDays(-8), 1, RunOutcome.Crashed));
        var crashed = await Save(Run(Tiers, Noon.AddDays(-2), 1, RunOutcome.Crashed));
        var cut = await Save(Run("rebuild-leaderboards", Noon.AddDays(-1), 1, RunOutcome.CutShort));
        await Save(Run(Tiers, Noon));

        Assert.Equal([cut.Id, crashed.Id], (await _runs.GetCrashes(Noon.AddDays(-7), CancellationToken.None)).Select(run => run.Id));
    }
}
