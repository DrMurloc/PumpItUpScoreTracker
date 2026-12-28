using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class SeasonalBestWriterTests : IAsyncLifetime
{
    private const short Fall2026 = 20264;
    private static readonly SeasonId Fall = SeasonId.From(2026, 4);
    private static readonly DateTimeOffset InFall = new(2026, 11, 15, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LongAgo = new(2025, 5, 1, 20, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public SeasonalBestWriterTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFPhoenixRecordsRepository Records() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()), Mock.Of<IChartRepository>(),
            new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())), Mock.Of<IMediator>(),
            Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(_fixture.DbContextFactory));

    private static SeasonalBestWriter Writer(EFPhoenixRecordsRepository records)
    {
        var offset = TimeSpan.FromHours(-5);
        var seasons = new Mock<ISeasonReader>();
        seasons.Setup(s => s.GetSeasons(It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new SeasonRecord(Fall, "Fall 2026", new DateTimeOffset(new DateTime(2026, 10, 1, 0, 0, 0), offset),
                new DateTimeOffset(new DateTime(2026, 12, 31, 23, 59, 59), offset), null, false)
        });
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(InFall);
        return new SeasonalBestWriter(records, seasons.Object, clock.Object);
    }

    private async Task<int> CountRows(short season)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Set<PhoenixRecordEntity>().IgnoreQueryFilters()
            .CountAsync(e => e.SeasonId == season);
    }

    [Fact]
    [Trait("Verifies", "SEASON-006")]
    public async Task AnInWindowRunLandsASeasonRowBesideTheAllTimeOneAndLaterRunsRaiseIt()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        var records = Records();
        await records.UpdateBestAttempt(MixEnum.Phoenix2, userId,
            new RecordedPhoenixScore(chartId, PhoenixScore.From(985_000), PhoenixPlate.SuperbGame, false, InFall,
                ScoreJournalEntry.OfficialImportSource));
        var writer = Writer(records);

        await writer.Write(MixEnum.Phoenix2, userId, ScoreJournalEntry.OfficialImportSource,
            new[] { Candidate(chartId, 900_000, InFall) }, CancellationToken.None);

        Assert.Equal(900_000, (int)(await records.GetRecordedScore(MixEnum.Phoenix2, userId, chartId, Fall))!.Score!.Value);
        Assert.Equal(985_000, (int)(await records.GetRecordedScore(MixEnum.Phoenix2, userId, chartId))!.Score!.Value);

        await writer.Write(MixEnum.Phoenix2, userId, ScoreJournalEntry.OfficialImportSource,
            new[] { Candidate(chartId, 930_000, InFall.AddHours(1)) }, CancellationToken.None);

        Assert.Equal(930_000, (int)(await records.GetRecordedScore(MixEnum.Phoenix2, userId, chartId, Fall))!.Score!.Value);
        Assert.Equal(1, await CountRows(Fall2026));
    }

    [Fact]
    [Trait("Verifies", "SEASON-007")]
    public async Task AnOldCardFromAFirstEverImporterWritesNoSeasonRow()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        var records = Records();

        await Writer(records).Write(MixEnum.Phoenix2, userId, ScoreJournalEntry.OfficialImportSource,
            new[] { Candidate(chartId, 985_000, LongAgo) }, CancellationToken.None);

        Assert.Equal(0, await CountRows(Fall2026));
    }

    [Fact]
    [Trait("Verifies", "SEASON-011")]
    public async Task AWipedSeasonStaysWipedOnceTheCachedDictionaryExpires()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        var clock = new SteppableTime(DateTimeOffset.UtcNow);
        var records = new EFPhoenixRecordsRepository(_fixture.DbContextFactory,
            new MemoryCache(new MemoryCacheOptions { Clock = clock }), Mock.Of<IChartRepository>(),
            new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())), Mock.Of<IMediator>(),
            Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(_fixture.DbContextFactory));

        await records.UpdateBestAttempt(MixEnum.Phoenix2, userId,
            new RecordedPhoenixScore(chartId, PhoenixScore.From(900_000), PhoenixPlate.RoughGame, false, InFall,
                ScoreJournalEntry.OfficialImportSource), Fall);
        await records.UpdateBestAttempt(MixEnum.Phoenix2, userId,
            new RecordedPhoenixScore(chartId, PhoenixScore.From(930_000), PhoenixPlate.RoughGame, false, InFall,
                ScoreJournalEntry.OfficialImportSource), Fall);
        Assert.NotNull(await records.GetRecordedScore(MixEnum.Phoenix2, userId, chartId, Fall));

        await records.DeleteAllForUser(userId, MixEnum.Phoenix2);
        Assert.Equal(0, await CountRows(Fall2026));

        clock.Advance(TimeSpan.FromMinutes(6));

        Assert.Null(await records.GetRecordedScore(MixEnum.Phoenix2, userId, chartId, Fall));
    }

    private sealed class SteppableTime(DateTimeOffset now) : Microsoft.Extensions.Internal.ISystemClock
    {
        public DateTimeOffset UtcNow { get; private set; } = now;
        public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
    }

    private static SeasonalBestWriter.Candidate Candidate(Guid chartId, int score, DateTimeOffset at,
        bool raisedExistingRecord = false)
    {
        return new SeasonalBestWriter.Candidate(
            new RecordedPhoenixScore(chartId, PhoenixScore.From(score), PhoenixPlate.SuperbGame, false, at,
                ScoreJournalEntry.OfficialImportSource), raisedExistingRecord);
    }
}
