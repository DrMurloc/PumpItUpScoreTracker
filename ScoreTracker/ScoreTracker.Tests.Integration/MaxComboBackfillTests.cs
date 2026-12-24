using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class MaxComboBackfillTests : IAsyncLifetime
{
    private const int Solved = 947;
    private const int SolvedScore = 974009;
    private const int Stretch = EFMaxComboRepository.RowsAtOnce;

    private static readonly DateTimeOffset Now = new(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Rise = MixIds.For(MixEnum.Rise);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public MaxComboBackfillTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "HISTORY-015")]
    public async Task EveryMissingMaxComboIsFilledInAndNothingElseChanges()
    {
        var player = await _seed.SeedUserAsync();
        var counted = await ChartWithNotes(950);
        var miscounted = await ChartWithNotes(1000);
        var uncounted = await _seed.SeedPhoenixChartAsync();
        await SeedUnjudgedRows(player, counted);
        const int farIn = 2 * Stretch + 100;
        await Seed(
            Record(1, player, uncounted, Rise), Play(1, player, uncounted, Rise),
            Record(farIn, player, counted, MixIds.Phoenix), Play(farIn, player, counted, MixIds.Phoenix),
            Record(farIn + 1, player, uncounted, MixIds.Phoenix, isBroken: true),
            Play(farIn + 1, player, uncounted, MixIds.Phoenix, isBroken: true),
            Record(farIn + 2, player, miscounted, MixIds.Phoenix), Play(farIn + 2, player, miscounted, MixIds.Phoenix),
            Record(farIn + 3, player, counted, MixIds.Phoenix2, maxCombo: 5),
            Play(farIn + 3, player, counted, MixIds.Phoenix2, maxCombo: 5),
            Record(farIn + 4, player, uncounted, Rise, season: 4),
            Play(farIn + 4, player, uncounted, Rise, isStageBreak: true));
        var before = await MaxCombos();
        var watch = new SqlWatch();

        await Backfill(watch);

        var after = await MaxCombos();
        var filled = new[] { ("record", Id(1)), ("play", Id(1)), ("record", Id(farIn)), ("play", Id(farIn)) };
        Assert.All(filled, row => Assert.Equal((null, Solved), (before[row], after[row])));
        Assert.Equal(before.Where(row => !filled.Contains(row.Key)), after.Where(row => !filled.Contains(row.Key)));
        Assert.Equal(filled.Length, watch.Changes.Count);
        Assert.All(watch.Changes, change => Assert.Equal(1, change.Rows));
        Assert.Equal(0, watch.Commits);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-015")]
    public async Task ARunCutOffInTheMiddleKeepsWhatItFilledInAndTheNextOneFillsInTheRest()
    {
        const int missing = 20;
        const int managed = 12;
        var player = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync();
        await Seed(Enumerable.Range(1, missing).Select(n => Play(n, player, chart, Rise)).ToArray());
        var cutOff = new SqlWatch();
        cutOff.AfterChange = _ => cutOff.Changes.Count == managed ? throw new CutOffException() : Task.CompletedTask;

        await Assert.ThrowsAsync<CutOffException>(() => Backfill(cutOff));

        Assert.Equal(managed, (await MaxCombos()).Count(row => row.Value == Solved));

        var next = new SqlWatch();
        await Backfill(next);

        Assert.All(await MaxCombos(), row => Assert.Equal(Solved, row.Value));
        Assert.Equal(missing - managed, next.Changes.Count);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-015")]
    public async Task AnImportThatWritesToTheSameRowsGetsThroughWhileItWorks()
    {
        var player = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync();
        await Seed(Enumerable.Range(1, 5).Select(n => Play(n, player, chart, Rise)).ToArray());
        var imports = 0;
        var watch = new SqlWatch();
        watch.AfterChange = async _ =>
        {
            await using var import = await _fixture.DbContextFactory.CreateDbContextAsync();
            imports += await import.Database.ExecuteSqlRawAsync(
                "SET LOCK_TIMEOUT 1000; UPDATE scores.ScoreEventJournal SET IsBest = 0 WHERE Id = {0}",
                Id(watch.Changes.Count));
        };

        await Backfill(watch);

        Assert.Equal(5, imports);
    }

    [Fact]
    public async Task ARunNeverMakesSqlServerReadTheWholeTableForStatisticsFirst()
    {
        var player = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync();
        await SeedUnjudgedRows(player, chart);
        await Seed(Record(1, player, chart, Rise), Play(1, player, chart, Rise));
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlRawAsync(
            """
            DECLARE @forget nvarchar(max) = (
                SELECT STRING_AGG(CONCAT('DROP STATISTICS scores.', OBJECT_NAME(object_id), '.', name), ';')
                FROM sys.stats WHERE auto_created = 1
                  AND object_id IN (OBJECT_ID('scores.PhoenixRecord'), OBJECT_ID('scores.ScoreEventJournal')));
            EXEC (@forget);
            """);
        var watch = new SqlWatch();

        await Backfill(watch);

        Assert.Equal(2, watch.Changes.Count);
        Assert.Empty(await database.Database.SqlQueryRaw<string>(
            """
            SELECT COL_NAME(s.object_id, c.column_id) AS Value
            FROM sys.stats s JOIN sys.stats_columns c ON c.object_id = s.object_id AND c.stats_id = s.stats_id
            WHERE s.auto_created = 1
              AND s.object_id IN (OBJECT_ID('scores.PhoenixRecord'), OBJECT_ID('scores.ScoreEventJournal'))
            """).ToArrayAsync());
    }

    private Task Backfill(SqlWatch watch)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var context = new Mock<ConsumeContext<BackfillMaxCombosCommand>>();
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return new BackfillMaxCombosConsumer(
                new EFMaxComboRepository(watch.On(_fixture), cache),
                new EFChartRepository(cache, _fixture.DbContextFactory),
                NullLogger<BackfillMaxCombosConsumer>.Instance)
            .Consume(context.Object);
    }

    private async Task<Guid> ChartWithNotes(int noteCount)
    {
        var chart = await _seed.SeedPhoenixChartAsync();
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.ChartMix.Where(c => c.ChartId == chart)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.NoteCount, noteCount));
        return chart;
    }

    private async Task Seed(params object[] rows)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.AddRange(rows);
        await database.SaveChangesAsync();
    }

    private async Task SeedUnjudgedRows(Guid player, Guid chart)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlRawAsync(
            """
            INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, SeasonId, RecordedDate, Score, IsBroken)
            SELECT CONVERT(uniqueidentifier, '00000000-0000-0000-0000-' + RIGHT(CONCAT('00000000000', value), 12)),
                   {0}, {1}, {2}, value, {3}, 900000, 0
            FROM GENERATE_SERIES(2, {4});
            INSERT scores.ScoreEventJournal (Id, EventId, UserId, ChartId, MixId, OccurredAt, Source, Score, IsBroken,
                                             IsStageBroken, IsNonLifebarBreak, IsWalkOff, IsBest)
            SELECT CONVERT(uniqueidentifier, '00000000-0000-0000-0000-' + RIGHT(CONCAT('00000000000', value), 12)),
                   NEWID(), {0}, {1}, {2}, DATEADD(minute, -value, {3}), 'officialImport', 900000, 0, 0, 0, 0, 1
            FROM GENERATE_SERIES(2, {4});
            """, player, chart, TestDataSeeder.Phoenix2MixId, Now, 2 * Stretch + 50);
    }

    private static Guid Id(int place) => new($"00000000-0000-0000-0000-{place:d12}");

    private static PhoenixRecordEntity Record(int place, Guid player, Guid chart, Guid mix, bool isBroken = false,
        int? maxCombo = null, short season = 0) =>
        new()
        {
            Id = Id(place), UserId = player, ChartId = chart, MixId = mix, SeasonId = season, RecordedDate = Now,
            Score = SolvedScore, IsBroken = isBroken, Source = "officialImport", Perfects = 900, Greats = 40, Goods = 5,
            Bads = 2, Misses = 3, MaxCombo = maxCombo
        };

    private static ScoreEventJournalEntity Play(int place, Guid player, Guid chart, Guid mix, bool isBroken = false,
        int? maxCombo = null, bool isStageBreak = false) =>
        new()
        {
            Id = Id(place), EventId = Guid.NewGuid(), UserId = player, ChartId = chart, MixId = mix,
            OccurredAt = Now.AddMinutes(place), Source = "officialImport", Score = isStageBreak ? null : SolvedScore,
            IsBroken = isBroken || isStageBreak, IsStageBroken = isStageBreak, Perfects = 900, Greats = 40, Goods = 5,
            Bads = 2, Misses = 3, MaxCombo = maxCombo
        };

    private async Task<SortedDictionary<(string Store, Guid Id), int?>> MaxCombos()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var rows = new SortedDictionary<(string, Guid), int?>();
        foreach (var record in await database.Set<PhoenixRecordEntity>().IgnoreQueryFilters()
                     .Select(r => new { r.Id, r.MaxCombo }).ToArrayAsync())
            rows[("record", record.Id)] = record.MaxCombo;
        foreach (var play in await database.Set<ScoreEventJournalEntity>()
                     .Select(r => new { r.Id, r.MaxCombo }).ToArrayAsync())
            rows[("play", play.Id)] = play.MaxCombo;
        return rows;
    }
}
