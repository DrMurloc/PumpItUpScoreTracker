using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.OfficialMirror.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class PlayerMergeTests : IAsyncLifetime
{
    private const int RowsAtOnce = 100;

    private static readonly DateTimeOffset FirstWeek = new(2026, 7, 5, 16, 30, 0, TimeSpan.Zero);
    private static readonly Guid Account = Guid.NewGuid();

    private readonly SqlServerFixture _fixture;

    public PlayerMergeTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "RENAME-008")]
    [Trait("Verifies", "RENAME-014")]
    public async Task AHistoryOfManyPiecesEndsAsItDidInOneStep()
    {
        var (old, candidate, weeks) = await Seed(weeks: 5, boards: 90);
        await SeedCandidateRows(candidate, weeks[3], weeks[4]);
        var expected = Merged(await Rows(), old, candidate);
        var watch = new SqlWatch();

        var outcome = await Merge(watch, old, candidate);

        Assert.Equal(MergeOutcome.Merged, outcome);
        Assert.Equal(expected, await Rows());
        Assert.All(watch.Changes, change => Assert.InRange(change.Rows, 0, RowsAtOnce));
        Assert.Equal(5 * 90 / RowsAtOnce + 1, watch.Commits);
        await AssertOnlyTheCandidateIsLeft(old, candidate);
    }

    [Fact]
    [Trait("Verifies", "RENAME-014")]
    public async Task AMergeCutOffInTheMiddleKeepsTheNewestWeeksAndTheNextOneMovesTheRest()
    {
        var (old, candidate, weeks) = await Seed(weeks: 5, boards: 90);
        await SeedCandidateRows(candidate, weeks[3], weeks[4]);
        var expected = Merged(await Rows(), old, candidate);
        var cutOff = new SqlWatch();
        cutOff.AfterChange = _ => cutOff.Commits == 2 ? throw new CutOffException() : Task.CompletedTask;

        await Assert.ThrowsAsync<CutOffException>(() => Merge(cutOff, old, candidate));

        var halfway = await Rows();
        var stillOld = halfway.Where(r => r.PlayerId == old).ToArray();
        Assert.Equal(5 * 90 - 2 * RowsAtOnce, stillOld.Length);
        Assert.True(stillOld.Max(r => r.SnapshotId) <=
                    halfway.Where(r => r.PlayerId == candidate).Min(r => r.SnapshotId));
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            Assert.Equal(Account, (await database.Set<OfficialPlayerEntity>().SingleAsync(p => p.Id == old)).UserId);
            Assert.Equal(2, await database.Set<OfficialWeeklyHighlightEntity>()
                .CountAsync(h => h.PlayerId == old || h.DethronedPlayerId == old));
        }

        await Merge(new SqlWatch(), old, candidate);

        Assert.Equal(expected, await Rows());
        await AssertOnlyTheCandidateIsLeft(old, candidate);
    }

    [Fact]
    [Trait("Verifies", "RENAME-014")]
    public async Task AnImportThatWritesToTheSameTableGetsThroughWhileALongHistoryMoves()
    {
        var (old, candidate, weeks) = await Seed(weeks: 10, boards: 300);
        var others = await Players("OTHER#3");
        await Fill(others[0], weeks[..1], 300);
        var imports = 0;
        var watch = new SqlWatch();
        watch.AfterChange = async sql =>
        {
            if (imports == 3 || !sql.StartsWith("UPDATE", StringComparison.Ordinal)) return;
            await using var import = await _fixture.DbContextFactory.CreateDbContextAsync();
            await import.Database.ExecuteSqlRawAsync(
                """
                SET LOCK_TIMEOUT 1000;
                UPDATE TOP (1) scores.OfficialLeaderboardPlacement SET Score = Score + 1 WHERE PlayerId = {0};
                INSERT scores.OfficialLeaderboardPlacement (SnapshotId, LeaderboardId, PlayerId, Place, Score, IsSupplemented)
                VALUES ({1}, 1, {0}, 1, 990000, 0);
                """, others[0], weeks[^1] + 1 + imports);
            imports++;
        };

        await Merge(watch, old, candidate);

        Assert.Equal(3, imports);
        Assert.DoesNotContain(await Rows(), r => r.PlayerId == old);
    }

    [Fact]
    [Trait("Verifies", "RENAME-009")]
    public async Task AnAccountLinkedToTheCandidateMeanwhileDoesNotLeaveTheHistoryInHalves()
    {
        var (old, candidate, _) = await Seed(weeks: 3, boards: 90);
        var newcomer = Guid.NewGuid();
        var watch = new SqlWatch();
        watch.AfterCommit = async () =>
        {
            if (watch.Commits == 1)
                await new EFOfficialPlayerIdentityRepository(_fixture.DbContextFactory)
                    .LinkPlayer(MixEnum.Phoenix2, "NEW#2", newcomer, FirstWeek, CancellationToken.None);
        };

        Assert.Equal(MergeOutcome.Merged, await Merge(watch, old, candidate));

        Assert.All(await Rows(), r => Assert.Equal(candidate, r.PlayerId));
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(newcomer, (await database.Set<OfficialPlayerEntity>().SingleAsync()).UserId);
    }

    [Fact]
    [Trait("Verifies", "RENAME-010")]
    public async Task AMergeWhoseLastPieceLandedSaysSoAtOnce()
    {
        var (old, candidate, _) = await Seed(weeks: 1, boards: 90);
        using var stop = new CancellationTokenSource();
        var watch = new SqlWatch { AfterCommit = stop.CancelAsync };

        Assert.Equal(MergeOutcome.Merged, await Merge(watch, old, candidate, stop.Token));
    }

    private Task<MergeOutcome> Merge(SqlWatch watch, int old, int candidate, CancellationToken ct = default) =>
        new EFOfficialPlayerIdentityRepository(watch.On(_fixture)).MergePlayers(old, candidate, ct);

    private async Task<(int Old, int Candidate, int[] Weeks)> Seed(int weeks, int boards)
    {
        var players = await Players("OLD#1", "NEW#2");
        var snapshots = new EFOfficialSnapshotRepository(_fixture.DbContextFactory,
            new MemoryCache(new MemoryCacheOptions()));
        var ids = new int[weeks];
        for (var week = 0; week < weeks; week++)
        {
            var at = FirstWeek.AddDays(7 * week);
            ids[week] = await snapshots.CreateRun(MixEnum.Phoenix2, false, at, CancellationToken.None);
            await snapshots.Seal(ids[week], at.AddHours(1), CancellationToken.None);
        }

        await Fill(players[0], ids, boards);
        await new EFOfficialPlayerIdentityRepository(_fixture.DbContextFactory)
            .LinkPlayer(MixEnum.Phoenix2, "OLD#1", Account, FirstWeek, CancellationToken.None);
        await new EFOfficialRecordRepository(_fixture.DbContextFactory).WriteHighlights(ids[0], MixEnum.Phoenix2, new[]
        {
            new HighlightRow(HighlightKinds.Debut, 1, players[0], null, null, null, null, null, null, 1, null, null),
            new HighlightRow(HighlightKinds.NewNumberOne, 1, players[1], players[0], null, null, null, null, null, 1,
                null, null)
        }, false, CancellationToken.None);
        return (players[0], players[1], ids);
    }

    private async Task<int[]> Players(params string[] tags) =>
        (await new EFOfficialSnapshotRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())).EnsurePlayers(MixEnum.Phoenix2,
            tags.Select(t => (t, (Uri?)null)).ToArray(), FirstWeek, CancellationToken.None))
        .Select(p => p.Id).ToArray();

    private async Task Fill(int player, int[] weeks, int boards)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        foreach (var week in weeks)
            await database.Database.ExecuteSqlRawAsync(
                """
                INSERT scores.OfficialLeaderboardPlacement (SnapshotId, LeaderboardId, PlayerId, Place, Score, IsSupplemented)
                SELECT {0}, value, {1}, 5, 900000 + value, CASE WHEN value % 6 = 0 THEN 1 ELSE 0 END
                FROM GENERATE_SERIES(1, {2})
                """, week, player, boards);
    }

    private async Task SeedCandidateRows(int candidate, params int[] weeks)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        foreach (var week in weeks)
            await database.Database.ExecuteSqlRawAsync(
                """
                INSERT scores.OfficialLeaderboardPlacement (SnapshotId, LeaderboardId, PlayerId, Place, Score, IsSupplemented)
                SELECT {0}, value, {1}, 7, 800000 + value, CASE WHEN value % 4 = 0 THEN 1 ELSE 0 END
                FROM GENERATE_SERIES(1, 120) WHERE value % 2 = 0
                """, week, candidate);
    }

    private sealed record Row(int SnapshotId, int LeaderboardId, int Place, int PlayerId, decimal Score,
        bool IsSupplemented);

    private async Task<Row[]> Rows()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<OfficialLeaderboardPlacementEntity>()
            .OrderBy(p => p.SnapshotId).ThenBy(p => p.LeaderboardId).ThenBy(p => p.Place)
            .Select(p => new Row(p.SnapshotId, p.LeaderboardId, p.Place, p.PlayerId, p.Score, p.IsSupplemented))
            .ToArrayAsync();
    }

    private static Row[] Merged(Row[] before, int old, int candidate) =>
        before.GroupBy(r => (r.SnapshotId, r.LeaderboardId)).SelectMany(board =>
            {
                var theirs = board.Where(r => r.PlayerId == candidate).ToArray();
                var ours = board.Where(r => r.PlayerId == old).ToArray();
                var isOldKept = theirs.Length == 0 ||
                                (theirs.All(r => r.IsSupplemented) && ours.Any(r => !r.IsSupplemented));
                var gone = ours.Length > 0 && isOldKept ? theirs : ours;
                return board.Except(gone).Select(r => r.PlayerId == old ? r with { PlayerId = candidate } : r);
            })
            .OrderBy(r => r.SnapshotId).ThenBy(r => r.LeaderboardId).ThenBy(r => r.Place)
            .ToArray();

    private async Task AssertOnlyTheCandidateIsLeft(int old, int candidate)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.False(await database.Set<OfficialPlayerEntity>().AnyAsync(p => p.Id == old));
        Assert.Equal(Account, (await database.Set<OfficialPlayerEntity>().SingleAsync(p => p.Id == candidate)).UserId);
        Assert.Equal(new int?[] { candidate, candidate }, await database.Set<OfficialWeeklyHighlightEntity>()
            .OrderBy(h => h.Id).Select(h => h.PlayerId).ToArrayAsync());
        Assert.False(await database.Set<OfficialWeeklyHighlightEntity>().AnyAsync(h => h.DethronedPlayerId == old));
    }
}
