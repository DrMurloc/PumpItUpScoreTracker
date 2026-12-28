using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class SupplementRollupTests : IAsyncLifetime
{
    private const int ChartBoards = 110;
    private const int StalePlayers = 8;
    private const int EnoughToLockATable = 46;
    private const int RowsSwappedAtOnce = 50;

    private static readonly DateTimeOffset LastWeek = new(2026, 12, 13, 16, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ThisWeek = LastWeek.AddDays(7);
    private static readonly CancellationToken None = CancellationToken.None;

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private readonly Mock<IPlayerStatsReader> _stats = new();

    public SupplementRollupTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "SUPPL-006")]
    [Trait("Verifies", "SUPPL-007")]
    [Trait("Verifies", "SUPPL-008")]
    [Trait("Verifies", "SUPPL-009")]
    [Trait("Verifies", "SUPPL-013")]
    public async Task ManySmallPiecesEndAsTheOldRollUpDidAndNoPlayerIsEverOffABoardMeanwhile()
    {
        var week = await Seed();
        var before = (await Supplemented(week.Id)).ToHashSet();
        var watch = new SqlWatch();
        watch.AfterCommit = async () =>
        {
            var now = await Supplemented(week.Id);
            Assert.Equal(ChartBoardsOf(week.Regular, before), ChartBoardsOf(week.Regular, now));
            Assert.InRange(before.Except(now).Count() + now.Except(before).Count(), 0, watch.Commits * RowsSwappedAtOnce);
        };

        await RollUp(watch);

        Assert.Equal(week.Expected, await Supplemented(week.Id));
        Assert.Equal(week.Official, await Rows(week.Id, PlacementScope.OfficialOnly));
        Assert.Null(await Snapshots().GetPlayerByUsername(MixEnum.Phoenix2, "MANUAL#1", None));
        Assert.Contains(await Highlights(week.Id), h => h.Kind == HighlightKinds.WeeklyPulse && h.Level != StalePlayers);

        var again = new SqlWatch();
        await RollUp(again);

        Assert.Equal(week.Expected, await Supplemented(week.Id));
        Assert.Equal(1, again.Commits);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-013")]
    public async Task ARollUpCutOffInTheMiddleLeavesEveryRowOldOrNewAndTheNextOneCarriesOn()
    {
        const int managed = 10;
        var week = await Seed();
        var before = await Supplemented(week.Id);
        var highlights = await Highlights(week.Id);
        var cutOff = new SqlWatch();
        cutOff.AfterCommit = () => cutOff.Commits == managed ? throw new CutOffException() : Task.CompletedTask;

        await Assert.ThrowsAsync<CutOffException>(() => RollUp(cutOff));

        var halfway = await Supplemented(week.Id);
        Assert.Empty(halfway.Except(before).Except(week.Expected));
        Assert.InRange(before.Except(halfway).Count() + halfway.Except(before).Count(),
            (managed - 2) * RowsSwappedAtOnce, managed * RowsSwappedAtOnce);
        Assert.Equal(ChartBoardsOf(week.Regular, before), ChartBoardsOf(week.Regular, halfway));
        Assert.Equal(highlights, await Highlights(week.Id));

        var next = new SqlWatch();
        await RollUp(next);

        Assert.Equal(week.Expected, await Supplemented(week.Id));
        Assert.NotEqual(highlights, await Highlights(week.Id));
        Assert.InRange(next.Commits, managed, TotalPieces - managed + 3);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-013")]
    public async Task AnImportThatWritesToTheSameTableGetsThroughWhileItWorks()
    {
        var week = await Seed(EnoughToLockATable);
        var elsewhere = week.Official[^1];
        var imports = 0;
        var watch = new SqlWatch();
        watch.AfterChange = async _ =>
        {
            if (imports == 3) return;
            await using var import = await _fixture.DbContextFactory.CreateDbContextAsync();
            await import.Database.ExecuteSqlRawAsync(
                """
                SET LOCK_TIMEOUT 1000;
                UPDATE scores.OfficialLeaderboardPlacement SET Score = Score
                WHERE SnapshotId = {0} AND LeaderboardId = {1} AND Place = {2} AND PlayerId = {3};
                INSERT scores.OfficialLeaderboardPlacement (SnapshotId, LeaderboardId, PlayerId, Place, Score, IsSupplemented)
                VALUES ({4}, {1}, {3}, 1, 990000, 0);
                """, week.Id, elsewhere.LeaderboardId, elsewhere.Place, elsewhere.PlayerId, week.Id + 1 + imports);
            imports++;
        };

        await RollUp(watch);

        Assert.Equal(3, imports);
        Assert.Equal(week.Expected, await Supplemented(week.Id));
    }

    private static int[] ChartBoardsOf(int player, IEnumerable<PlacementRow> rows) =>
        rows.Where(r => r.PlayerId == player && r.Score > 100_000).Select(r => r.LeaderboardId).Order().ToArray();

    private static int TotalPieces => ChartBoards * (StalePlayers + 1 + 8) / RowsSwappedAtOnce + 2;

    private sealed record Week(int Id, PlacementRow[] Official, PlacementRow[] Expected, int Regular);

    private async Task<Week> Seed(int stalePlayers = StalePlayers)
    {
        var snapshots = Snapshots();
        var charts = new Guid[ChartBoards];
        var boards = new int[ChartBoards];
        for (var i = 0; i < ChartBoards; i++)
        {
            charts[i] = await _seed.SeedPhoenixChartAsync(26);
            boards[i] = (await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, $"Song {i} S26", charts[i],
                "Single", 26, None)).Id;
        }

        var ranking = (await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Rating, PumbilityBoards.Combined,
            null, null, null, None)).Id;
        var listed = await Players("TOP#1", "MIDDLE#1", "BOTTOM#1", "LISTED#1");
        var stale = await Players(Enumerable.Range(1, stalePlayers).Select(i => $"STALE{i}#1").ToArray());

        var previous = await SealedWeek(LastWeek);
        await snapshots.WritePlacements(previous, new[]
        {
            new PlacementRow(boards[0], listed[0], 1, 980_000), new PlacementRow(boards[0], stale[0], 2, 970_000, true)
        }, None);
        var week = await SealedWeek(ThisWeek);
        var official = boards.SelectMany((board, i) => new[]
            {
                new PlacementRow(board, listed[0], 1, 990_000), new PlacementRow(board, listed[1], 2, 950_000),
                new PlacementRow(board, listed[2], 3, 905_000)
            }.Concat(i % 10 == 0 ? new[] { new PlacementRow(board, listed[3], 4, 700_000) } : []))
            .Append(new PlacementRow(ranking, listed[0], 1, 15_002.5m))
            .Append(new PlacementRow(ranking, listed[1], 2, 15_000.12m))
            .ToArray();
        await snapshots.WritePlacements(week, official, None);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Database.ExecuteSqlRawAsync(
                """
                INSERT scores.OfficialLeaderboardPlacement (SnapshotId, LeaderboardId, PlayerId, Place, Score, IsSupplemented)
                SELECT {0}, board.Id, player.Id, 10 + player.Id, 600000 - player.Id, 1
                FROM scores.OfficialLeaderboard board CROSS JOIN scores.OfficialPlayer player
                WHERE board.LeaderboardType = 'Chart' AND player.Username LIKE 'STALE%'
                """, week);
        }

        var regular = (await Players("PLAYER1#1"))[0];
        await snapshots.WritePlacements(week,
            boards.Select(board => new PlacementRow(board, regular, 9, 800_000, true)).ToArray(), None);
        await new EFOfficialRecordRepository(_fixture.DbContextFactory).WriteHighlights(week, MixEnum.Phoenix2, new[]
        {
            new HighlightRow(HighlightKinds.WeeklyPulse, 1, null, null, null, null, null, StalePlayers, null, 1, 2, 3)
        }, true, None);

        var ledger = new Dictionary<string, int[]>();
        var ratings = new Dictionary<Guid, double>();
        for (var i = 1; i <= 6; i++)
            ratings[await Account($"PLAYER{i}#1", scores: Scores(900_000 + 10_000 * i))] = 14_999.123 + i;
        await Account("LISTED#1", scores: Scores(999_000));
        await Account("same #1", scores: Scores(930_000), newest: ThisWeek.AddDays(-20));
        await Account("SAME#1", scores: Scores(940_000), newest: ThisWeek.AddDays(-2));
        await Account("PRIVATE#1", scores: Scores(960_000), isPublic: false);
        await Account("MANUAL#1", scores: Scores(960_000), source: "manual");
        await Account(null, scores: Scores(960_000));
        _stats.Setup(s => s.GetStats(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> users, CancellationToken _) => users
                .Where(ratings.ContainsKey).Select(u => Stats(u, ratings[u])).ToArray());

        var folded = (await Players(Enumerable.Range(1, 6).Select(i => $"PLAYER{i}#1").Append("SAME#1").ToArray()))
            .Append(listed[3]).ToArray();
        var best = Enumerable.Range(1, 6).Select(i => 900_000 + 10_000 * i).Append(940_000).Append(999_000).ToArray();
        var expected = boards.SelectMany((board, i) => SupplementMerge.RowsToStore(board,
                official.Where(r => r.LeaderboardId == board).ToArray(),
                folded.Select((player, p) => (player, (decimal)(best[p] + i))).ToArray()))
            .Concat(SupplementMerge.RowsToStore(ranking, official.Where(r => r.LeaderboardId == ranking).ToArray(),
                    Enumerable.Range(1, 6).Select(i => (folded[i - 1], (decimal)(14_999.123 + i))).ToArray())
                .Select(r => r with { Score = decimal.Round(r.Score, 2) }));
        return new Week(week, Ordered(official), Ordered(expected), regular);

        (Guid, int)[] Scores(int first) => charts.Select((chart, i) => (chart, first + i)).ToArray();
    }

    private async Task<Guid> Account(string? tag, (Guid Chart, int Score)[] scores, DateTimeOffset? newest = null,
        bool isPublic = true, string source = "officialImport")
    {
        var user = await _seed.SeedUserAsync(isPublic: isPublic);
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.User.Where(u => u.Id == user).ExecuteUpdateAsync(u => u.SetProperty(x => x.GameTag, tag));
        database.AddRange(scores.Select((s, i) => new PhoenixRecordEntity
        {
            Id = Guid.NewGuid(), UserId = user, ChartId = s.Chart, MixId = MixIds.Phoenix2, Score = s.Score,
            Source = source, RecordedDate = (newest ?? ThisWeek).AddMinutes(-i)
        }));
        await database.SaveChangesAsync();
        return user;
    }

    private static PlayerStatsRecord Stats(Guid user, double rating) =>
        new(user, 0, 20, 0, 0, 0, rating, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    private async Task<int> SealedWeek(DateTimeOffset at)
    {
        var id = await Snapshots().CreateRun(MixEnum.Phoenix2, false, at, None);
        await Snapshots().Seal(id, at.AddHours(1), None);
        return id;
    }

    private async Task<int[]> Players(params string[] tags) =>
        (await Snapshots().EnsurePlayers(MixEnum.Phoenix2, tags.Select(t => (t, (Uri?)null)).ToArray(), LastWeek, None))
        .Select(p => p.Id).ToArray();

    private EFOfficialSnapshotRepository Snapshots() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

    private Task RollUp(SqlWatch watch)
    {
        var database = watch.On(_fixture);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(ThisWeek.AddHours(1));
        var scores = new EFPhoenixRecordsRepository(database, cache, Mock.Of<IChartRepository>(),
            new EFXXChartAttemptRepository(database, new MemoryCache(new MemoryCacheOptions())), Mock.Of<IMediator>(), _stats.Object, new PeerScoreStore(database));
        var context = new Mock<ConsumeContext<RollUpSupplementedLeaderboardsCommand>>();
        context.SetupGet(c => c.Message).Returns(new RollUpSupplementedLeaderboardsCommand(MixEnum.Phoenix2));
        context.SetupGet(c => c.CancellationToken).Returns(None);
        return new SupplementRollupSaga(new EFOfficialSnapshotRepository(database, new MemoryCache(new MemoryCacheOptions())),
                new EFOfficialRecordRepository(database), new EFOfficialPlayerIdentityRepository(database), scores,
                _stats.Object, new EFUserRepository(database, cache), cache, clock.Object,
                NullLogger<SupplementRollupSaga>.Instance)
            .Consume(context.Object);
    }

    private Task<PlacementRow[]> Supplemented(int week) => Rows(week, PlacementScope.IncludingSupplemented, true);

    private async Task<PlacementRow[]> Rows(int week, PlacementScope scope, bool onlySupplemented = false) =>
        Ordered((await Snapshots().GetPlacements(week, scope, None)).Where(r => !onlySupplemented || r.IsSupplemented));

    private async Task<HighlightRow[]> Highlights(int week) =>
        (await new EFOfficialRecordRepository(_fixture.DbContextFactory).GetHighlights(week, true, None)).ToArray();

    private static PlacementRow[] Ordered(IEnumerable<PlacementRow> rows) =>
        rows.OrderBy(r => r.LeaderboardId).ThenBy(r => r.Place).ThenBy(r => r.PlayerId).ToArray();
}
