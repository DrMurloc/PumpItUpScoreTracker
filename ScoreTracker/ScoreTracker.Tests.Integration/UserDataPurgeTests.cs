using System.Data.Common;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class UserDataPurgeTests : IAsyncLifetime
{
    private const int Piece = 200;
    private const int MoreThanTwoPieces = 450;

    private static readonly DateTimeOffset Now = new(2026, 8, 2, 0, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private int _planted;

    public UserDataPurgeTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "PURGE-004")]
    [Trait("Verifies", "PURGE-007")]
    public async Task ScoresOfMoreThanTwoPiecesAllGoAndNobodyElseLosesOne()
    {
        var chart = await _seed.SeedPhoenixChartAsync();
        var leaver = await PlayerWithScores(chart);
        var stayer = await PlayerWithScores(chart);
        var kept = await RowsOf(stayer);
        var watch = new DeleteWatch();

        await Ledger(watch).DeleteAllForUser(leaver);

        Assert.All(await RowsOf(leaver), table => Assert.Empty(table.Value));
        Assert.Equal(kept, await RowsOf(stayer));
        Assert.All(watch.Deletes, delete => Assert.InRange(delete.Rows, 0, Piece));
        Assert.Equal(MoreThanTwoPieces * EFAccountPurgeRepository.UserOwned.Length, watch.Deletes.Sum(d => d.Rows));
    }

    [Fact]
    [Trait("Verifies", "PURGE-007")]
    public async Task APassCutOffInTheMiddleKeepsWhatItDidAndTheNextOneFinishes()
    {
        var chart = await _seed.SeedPhoenixChartAsync();
        var leaver = await PlayerWithScores(chart);
        var stayer = await PlayerWithScores(chart);
        var kept = await RowsOf(stayer);

        await using (var somebodyElse = await _fixture.DbContextFactory.CreateDbContextAsync())
        await using (await somebodyElse.Database.BeginTransactionAsync())
        {
            await somebodyElse.Database.ExecuteSqlRawAsync(
                "UPDATE TOP (1) scores.ScoreEventJournal SET Score = Score WHERE UserId = {0} AND OccurredAt = {1}",
                leaver, Now.AddMinutes(MoreThanTwoPieces - 1));

            await Assert.ThrowsAsync<SqlException>(() => Ledger(secondsPerStatement: 5).DeleteAllForUser(leaver));
        }

        var left = await RowsOf(leaver);
        Assert.Equal(MoreThanTwoPieces - 2 * Piece, left[nameof(ScoreEventJournalEntity)].Length);
        Assert.Equal(MoreThanTwoPieces, left[nameof(PhoenixRecordEntity)].Length);

        await Ledger().DeleteAllForUser(leaver);

        Assert.All(await RowsOf(leaver), table => Assert.Empty(table.Value));
        Assert.Equal(kept, await RowsOf(stayer));
    }

    [Fact]
    [Trait("Verifies", "PURGE-007")]
    public async Task EveryPieceIsFollowedByARestAsLongAsItTook()
    {
        var chart = await _seed.SeedPhoenixChartAsync();
        var leaver = await PlayerWithScores(chart);
        var stayer = await PlayerWithScores(chart);
        var kept = await RowsOf(stayer);
        var watch = new DeleteWatch { SlowBy = TimeSpan.FromMilliseconds(400) };

        await UserDataPurge.DeleteAll(Watched(watch), new[] { typeof(ScoreEventJournalEntity) }, leaver);

        Assert.Equal(new[] { Piece, Piece, MoreThanTwoPieces - 2 * Piece }, watch.Deletes.Select(d => d.Rows));
        Assert.All(watch.Deletes.Zip(watch.Deletes.Skip(1)), pair =>
            Assert.True(Stopwatch.GetElapsedTime(pair.First.Ended, pair.Second.Started) >= 0.8 * watch.SlowBy,
                "A piece started before the one before it had been rested for."));
        Assert.Equal(kept, await RowsOf(stayer));
    }

    private EFAccountPurgeRepository Ledger(DeleteWatch? watch = null, int secondsPerStatement = 30)
    {
        return new EFAccountPurgeRepository(Watched(watch ?? new DeleteWatch(), secondsPerStatement),
            new MemoryCache(new MemoryCacheOptions()));
    }

    private WatchedFactory Watched(DeleteWatch watch, int secondsPerStatement = 30)
    {
        return new WatchedFactory(_fixture.ConnectionString, watch, secondsPerStatement);
    }

    private Guid NextInOrder()
    {
        return new Guid($"00000000-0000-0000-0000-{++_planted:x12}");
    }

    private async Task<Guid> PlayerWithScores(Guid chart)
    {
        var player = await _seed.SeedUserAsync();
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        for (var i = 0; i < MoreThanTwoPieces; i++)
            database.AddRange(
                new ScoreEventJournalEntity
                {
                    Id = NextInOrder(), EventId = Guid.NewGuid(), UserId = player, ChartId = chart,
                    MixId = TestDataSeeder.PhoenixMixId, OccurredAt = Now.AddMinutes(i), Source = "t", Score = 900_000
                },
                new PhoenixRecordEntity
                {
                    Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = TestDataSeeder.PhoenixMixId,
                    SeasonId = (short)i, RecordedDate = Now, Score = 900_000
                },
                new PhoenixRecordStatsEntity
                {
                    UserId = player, ChartId = Guid.NewGuid(), MixId = TestDataSeeder.PhoenixMixId
                },
                new BestAttemptEntity
                {
                    Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = TestDataSeeder.PhoenixMixId,
                    RecordedDate = Now, LetterGrade = "A"
                },
                new ScoreSessionEntity
                {
                    Id = Guid.NewGuid(), UserId = player, MixId = TestDataSeeder.PhoenixMixId, Source = "t",
                    StartedAt = Now, LastActivityAt = Now
                });
        await database.SaveChangesAsync();
        return player;
    }

    private async Task<Dictionary<string, string[]>> RowsOf(Guid player)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var rows = new Dictionary<string, string[]>();
        foreach (var type in EFAccountPurgeRepository.UserOwned)
        {
            var table = database.Model.FindEntityType(type)!.GetTableName();
            rows[type.Name] = await database.Database.SqlQueryRaw<string>(
                    $"SELECT CONVERT(varchar(36), Id) AS Value FROM scores.{table} WHERE UserId = {{0}} ORDER BY Id", player)
                .ToArrayAsync();
        }

        return rows;
    }

    private sealed record Delete(long Started, long Ended, int Rows);

    private sealed class DeleteWatch : DbCommandInterceptor
    {
        private long _started;

        public List<Delete> Deletes { get; } = new();

        public TimeSpan SlowBy { get; init; } = TimeSpan.Zero;

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            _started = Stopwatch.GetTimestamp();
            await Task.Delay(SlowBy, cancellationToken);
            return result;
        }

        public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            int result, CancellationToken cancellationToken = default)
        {
            Deletes.Add(new Delete(_started, Stopwatch.GetTimestamp(), result));
            return ValueTask.FromResult(result);
        }
    }

    private sealed class WatchedFactory(string connectionString, DeleteWatch watch, int secondsPerStatement)
        : IDbContextFactory<ChartAttemptDbContext>
    {
        public ChartAttemptDbContext CreateDbContext()
        {
            return new ChartAttemptDbContext(new DbContextOptionsBuilder<ChartAttemptDbContext>()
                .UseSqlServer(connectionString, sql => sql.CommandTimeout(secondsPerStatement))
                .AddInterceptors(watch).Options, VerticalModelContributions.All());
        }
    }
}
