using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ImportResultRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 8, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;

    public ImportResultRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFImportResultRepository Repo() => new(_fixture.DbContextFactory);

    private async Task<Guid> OpenRun(Guid userId, DateTimeOffset startedAt, Guid? sessionId = null)
    {
        var repo = Repo();
        var id = await repo.Open(userId, MixEnum.Phoenix, ImportKind.Standard, null, startedAt);
        if (sessionId is { } s) await repo.AttachSession(id, s);
        return id;
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public async Task AnInterruptedRunIsOfferedOnceAndThenNeverAgain()
    {
        var userId = Guid.NewGuid();
        var repo = Repo();
        var runId = await OpenRun(userId, Now.AddMinutes(-20));
        await repo.MarkInterrupted(runId, Now.AddMinutes(-5));

        var first = await repo.GetUnacknowledgedInterrupted(userId);
        Assert.NotNull(first);
        Assert.Equal(runId, first!.Id);

        await repo.Acknowledge(runId, Now);

        Assert.Null(await repo.GetUnacknowledgedInterrupted(userId));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public async Task AnInterruptedRunIsDroppedOnceTheyHaveImportedAgain()
    {
        var userId = Guid.NewGuid();
        var repo = Repo();
        var interrupted = await OpenRun(userId, Now.AddMinutes(-20));
        await repo.MarkInterrupted(interrupted, Now.AddMinutes(-15));

        var later = await OpenRun(userId, Now.AddMinutes(-10));
        await repo.Close(later, Now.AddMinutes(-9), ImportOutcome.Completed, 12);

        Assert.Null(await repo.GetUnacknowledgedInterrupted(userId));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public async Task TheNewestInterruptedRunWinsWhenTwoInARowDied()
    {
        var userId = Guid.NewGuid();
        var repo = Repo();
        var older = await OpenRun(userId, Now.AddMinutes(-40));
        await repo.MarkInterrupted(older, Now.AddMinutes(-35));
        var newer = await OpenRun(userId, Now.AddMinutes(-20));
        await repo.MarkInterrupted(newer, Now.AddMinutes(-15));

        var offered = await repo.GetUnacknowledgedInterrupted(userId);

        Assert.Equal(newer, offered!.Id);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public async Task AnotherPlayersInterruptedRunIsNeverOffered()
    {
        var mine = Guid.NewGuid();
        var theirs = Guid.NewGuid();
        var repo = Repo();
        var runId = await OpenRun(theirs, Now.AddMinutes(-20));
        await repo.MarkInterrupted(runId, Now.AddMinutes(-15));

        Assert.Null(await repo.GetUnacknowledgedInterrupted(mine));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-002")]
    public async Task MarkInterruptedNeverOverwritesARunsOwnVerdict()
    {
        var userId = Guid.NewGuid();
        var repo = Repo();
        var runId = await OpenRun(userId, Now.AddMinutes(-20));
        await repo.Close(runId, Now.AddMinutes(-18), ImportOutcome.CredentialRejected, null);

        await repo.MarkInterrupted(runId, Now);

        var recent = await repo.GetRecent(userId, 10);
        Assert.Equal(ImportOutcome.CredentialRejected, recent.Single().Outcome);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-002")]
    public async Task TheLastRunOfAMixIsItsNewestWhateverRanOnTheOthers()
    {
        var (userId, repo) = (Guid.NewGuid(), Repo());
        await OpenRun(userId, Now.AddDays(-2));
        var newest = await OpenRun(userId, Now.AddDays(-1));
        await OpenRun(Guid.NewGuid(), Now);
        await repo.Open(userId, MixEnum.Phoenix2, ImportKind.Standard, null, Now);

        Assert.Equal(newest, (await repo.GetLast(userId, MixEnum.Phoenix))?.Id);
        Assert.Null(await repo.GetLast(userId, MixEnum.Rise));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-007")]
    public async Task AbandonedRunsCloseSilentlyAndNothingElseMoves()
    {
        var userId = Guid.NewGuid();
        var repo = Repo();
        var abandoned = await OpenRun(userId, Now.AddDays(-3));
        var recent = await OpenRun(userId, Now.AddHours(-2));
        var finished = await OpenRun(userId, Now.AddDays(-4));
        await repo.Close(finished, Now.AddDays(-4).AddMinutes(1), ImportOutcome.PiuGameError, 0);
        var lapsed = Guid.NewGuid();
        await OpenRun(lapsed, Now.AddDays(-2));

        var closed = await repo.CloseAbandoned(Now.AddDays(-1), Now);

        Assert.Equal(2, closed);
        var rows = (await repo.GetRecent(userId, 10)).ToDictionary(r => r.Id);
        Assert.Equal(ImportOutcome.Interrupted, rows[abandoned].Outcome);
        Assert.Equal(Now, rows[abandoned].FinishedAt);
        Assert.Null(rows[recent].FinishedAt);
        Assert.Equal(ImportOutcome.PiuGameError, rows[finished].Outcome);
        Assert.Null(await repo.GetUnacknowledgedInterrupted(lapsed));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-008")]
    public async Task TheStartupPassGetsEveryUnfinishedRunInsideItsWindowNewestFirst()
    {
        var repo = Repo();
        var session = Guid.NewGuid();
        var older = await OpenRun(Guid.NewGuid(), Now.AddHours(-20), session);
        var newer = await OpenRun(Guid.NewGuid(), Now.AddMinutes(-3));
        var finished = await OpenRun(Guid.NewGuid(), Now.AddMinutes(-2));
        await repo.Close(finished, Now.AddMinutes(-1), ImportOutcome.Completed, 3);
        await OpenRun(Guid.NewGuid(), Now.AddHours(-30));
        await OpenRun(Guid.NewGuid(), Now);

        var found = await repo.GetUnfinishedStartedBetween(Now.AddDays(-1), Now);

        Assert.Equal(new[] { newer, older }, found.Select(r => r.Id));
        Assert.Equal(session, found[1].SessionId);
        Assert.All(found, r => Assert.Null(r.FinishedAt));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-009")]
    public async Task TheTickGetsOnlyRunsThatSavedAndThenFailed()
    {
        var repo = Repo();
        var failed = await OpenRun(Guid.NewGuid(), Now.AddHours(-2), Guid.NewGuid());
        await repo.Close(failed, Now.AddHours(-2).AddMinutes(3), ImportOutcome.PiuScoresError, 4);
        var completed = await OpenRun(Guid.NewGuid(), Now.AddHours(-2), Guid.NewGuid());
        await repo.Close(completed, Now.AddHours(-2).AddMinutes(3), ImportOutcome.Completed, 4);
        var noSession = await OpenRun(Guid.NewGuid(), Now.AddHours(-2));
        await repo.Close(noSession, Now.AddHours(-2).AddMinutes(1), ImportOutcome.CredentialRejected, null);
        var stale = await OpenRun(Guid.NewGuid(), Now.AddDays(-3), Guid.NewGuid());
        await repo.Close(stale, Now.AddDays(-3).AddMinutes(1), ImportOutcome.PiuGameError, 0);
        await OpenRun(Guid.NewGuid(), Now.AddMinutes(-1), Guid.NewGuid());
        await OpenRun(Guid.NewGuid(), Now.AddDays(-4), Guid.NewGuid());
        await repo.CloseAbandoned(Now.AddDays(-1), Now.AddMinutes(-2));

        var found = await repo.GetFailedSince(Now.AddDays(-1));

        Assert.Equal(failed, Assert.Single(found).Id);
    }

    [Theory]
    [MemberData(nameof(EveryOutcome))]
    [Trait("Verifies", "IMPHIST-002")]
    public async Task EveryOutcomeCanActuallyBeStored(ImportOutcome outcome)
    {
        var userId = Guid.NewGuid();
        var repo = Repo();
        var runId = await OpenRun(userId, Now.AddMinutes(-20));

        await repo.Close(runId, Now, outcome, 1);

        var stored = await repo.GetRecent(userId, 1);
        Assert.Equal(outcome, stored.Single().Outcome);
    }

    public static TheoryData<ImportOutcome> EveryOutcome()
    {
        var data = new TheoryData<ImportOutcome>();
        foreach (var outcome in Enum.GetValues<ImportOutcome>()) data.Add(outcome);
        return data;
    }

    [Fact]
    [Trait("Verifies", "ADMIN-023")]
    public async Task EachDaysEndsAreCountedByHowTheyEndedAndAnOpenOneIsNot()
    {
        var repo = Repo();
        var midnight = new DateTimeOffset(2026, 8, 10, 0, 0, 0, TimeSpan.Zero);
        foreach (var (finished, how) in new[]
                 {
                     (midnight.AddSeconds(-1), ImportOutcome.Completed), (midnight, ImportOutcome.Completed), (midnight.AddHours(23), ImportOutcome.Completed),
                     (midnight.AddHours(5), ImportOutcome.CredentialRejected), (midnight.AddDays(-2), ImportOutcome.Completed)
                 }) await repo.Close(await OpenRun(Guid.NewGuid(), finished.AddMinutes(-2)), finished, how, 1);
        await OpenRun(Guid.NewGuid(), Now);

        var today = new DateOnly(2026, 8, 10);
        Assert.Equal([(today.AddDays(-1), ImportOutcome.Completed, 1), (today, ImportOutcome.Completed, 2), (today, ImportOutcome.CredentialRejected, 1)],
            (await repo.CountByDay(today.AddDays(-1))).OrderBy(each => each.Day).ThenBy(each => each.Outcome));
    }
}
