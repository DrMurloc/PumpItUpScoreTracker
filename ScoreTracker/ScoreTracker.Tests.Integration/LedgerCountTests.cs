using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class LedgerCountTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Since = new(2026, 11, 25, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 18, 10, 0, TimeSpan.Zero);

    private static readonly Guid[] AtTheEdgesOfTheSlices =
    {
        new("00000000-0000-0000-0000-000000000001"), new("ffffffff-ffff-ffff-ffff-01ffffffffff"),
        new("00000000-0000-0000-0000-020000000000"), new("ffffffff-ffff-ffff-ffff-fdffffffffff"),
        new("00000000-0000-0000-0000-fe0000000000"), new("ffffffff-ffff-ffff-ffff-ffffffffffff")
    };

    private readonly SqlServerFixture _fixture;
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    public LedgerCountTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "WELCOME-005")]
    [Trait("Verifies", "WELCOME-006")]
    [Trait("Verifies", "WELCOME-016")]
    public async Task TheSlicesAddUpToWhatOneReadOfTheWholeTableCounts()
    {
        await Seed(AtTheEdgesOfTheSlices.Concat(Enumerable.Range(0, 30).Select(_ => Guid.NewGuid())).ToArray());

        var count = await Stats().Count(Since, CancellationToken.None);

        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(await database.Set<PhoenixRecordEntity>().LongCountAsync(), count.PhoenixRecords);
        Assert.Equal(36, count.PhoenixRecords);
        Assert.Equal(await database.Set<BestAttemptEntity>().LongCountAsync(), count.LegacyAttempts);
        var plays = await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.OccurredAt >= Since && e.Source != ScoreJournalEntry.BackfillSource)
            .GroupBy(e => e.OccurredAt.Date).Select(g => new { g.Key, Count = g.Count() })
            .OrderBy(g => g.Key).ToArrayAsync();
        Assert.Equal(plays.Select(p => new LedgerDayVolume(DateOnly.FromDateTime(p.Key), p.Count)), count.Days);
        Assert.Equal(3, count.Days.Count);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-016")]
    public async Task AVisitorReadsTheLastCountWhileTheScoresThemselvesAreLocked()
    {
        var stats = Stats();
        Assert.Null(await stats.GetLastCount(CancellationToken.None));
        await stats.Keep(new LedgerCount(1, 2, new[] { new LedgerDayVolume(new DateOnly(2026, 12, 23), 3) }), Now,
            CancellationToken.None);
        Assert.Equal(1, (await stats.GetLastCount(CancellationToken.None))!.PhoenixRecords);
        var latest = new LedgerCount(10, 20, new[] { new LedgerDayVolume(new DateOnly(2026, 12, 24), 30) });
        await stats.Keep(latest, Now.AddHours(6), CancellationToken.None);

        await using var somebodyElse = await _fixture.DbContextFactory.CreateDbContextAsync();
        await using var transaction = await somebodyElse.Database.BeginTransactionAsync();
        await somebodyElse.Database.ExecuteSqlRawAsync(
            "SELECT TOP (1) 1 FROM scores.PhoenixRecord WITH (TABLOCKX, HOLDLOCK); " +
            "SELECT TOP (1) 1 FROM scores.ScoreEventJournal WITH (TABLOCKX, HOLDLOCK);");
        var read = await stats.GetLastCount(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal((10, 20), (read!.PhoenixRecords, read.LegacyAttempts));
        Assert.Equal(latest.Days, read.Days);
        Assert.Equal(1, await somebodyElse.Set<LedgerCountEntity>().CountAsync());
    }

    private EFLedgerStatsRepository Stats() => new(_cache, _fixture.DbContextFactory);

    private async Task Seed(Guid[] players)
    {
        var chart = await new TestDataSeeder(_fixture.DbContextFactory).SeedPhoenixChartAsync();
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        foreach (var player in players)
        {
            database.Add(new UserEntity { Id = player, Name = "player", ProfileImage = "https://example.invalid/a.png" });
            for (short season = 0; season < 2; season++)
                database.Add(new PhoenixRecordEntity
                {
                    Id = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = MixIds.Phoenix2, SeasonId = season,
                    RecordedDate = Now, Score = 900_000
                });
            foreach (var at in new[]
                     {
                         Since.AddTicks(-1), Since, Now, new DateTimeOffset(2026, 12, 21, 0, 30, 0, TimeSpan.FromHours(9))
                     })
                database.Add(Play(player, chart, at));
        }

        database.Add(Play(Guid.NewGuid(), chart, Now));
        database.Add(new BestAttemptEntity
        {
            Id = Guid.NewGuid(), UserId = players[0], ChartId = chart, MixId = MixIds.XX, RecordedDate = Now,
            LetterGrade = "A"
        });
        await database.SaveChangesAsync();
    }

    private static ScoreEventJournalEntity Play(Guid player, Guid chart, DateTimeOffset at) =>
        new()
        {
            Id = Guid.NewGuid(), EventId = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = MixIds.Phoenix2,
            OccurredAt = at, Source = ScoreJournalEntry.OfficialImportSource, Score = 900_000
        };
}
