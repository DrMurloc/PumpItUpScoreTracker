using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class PeerScoreStoreTests : IAsyncLifetime
{
    private static readonly DateTimeOffset RecordedAt = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public PeerScoreStoreTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private PeerScoreStore Store() => new(_fixture.DbContextFactory);

    private EFPhoenixRecordsRepository Writer(PeerScoreStore? store = null) =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()),
            Mock.Of<IChartRepository>(), new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())),
            Mock.Of<IMediator>(), Mock.Of<IPlayerStatsReader>(), store ?? Store());

    [Fact]
    public async Task AScoreWrittenBehindTheStoreIsNotSeenUntilThePlayerIsEvicted()
    {
        var userId = await _seed.SeedUserAsync();
        var first = await _seed.SeedPhoenixChartAsync(20);
        var second = await _seed.SeedPhoenixChartAsync(20);
        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(first,
            PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var store = Store();
        var before = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(second,
            PhoenixScore.From(970_000), PhoenixPlate.SuperbGame, false, RecordedAt));
        var stale = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        store.Evict(userId, MixEnum.Phoenix);
        var after = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        Assert.Equal(first, Assert.Single(before).ChartId);
        Assert.Equal(first, Assert.Single(stale).ChartId);
        Assert.Equal(new[] { first, second }.OrderBy(g => g), after.Select(r => r.ChartId).OrderBy(g => g));
    }

    [Fact]
    public async Task APlayerEvictedWhileTheirRowsWereInFlightIsStaleInTheReadRatherThanAbsent()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var store = Store();
        store.Evict(userId, MixEnum.Phoenix);

        var read = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        Assert.Equal(chartId, Assert.Single(read).ChartId);
    }

    [Fact]
    public async Task RowsRefusedByAnEvictionAreServedOnceAndNotKept()
    {
        var userId = await _seed.SeedUserAsync();
        var first = await _seed.SeedPhoenixChartAsync(20);
        var second = await _seed.SeedPhoenixChartAsync(20);
        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(first,
            PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var store = Store();
        store.Evict(userId, MixEnum.Phoenix);
        await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(second,
            PhoenixScore.From(960_000), PhoenixPlate.SuperbGame, false, RecordedAt));
        store.Evict(userId, MixEnum.Phoenix);
        var after = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        Assert.Equal(new[] { first, second }.OrderBy(g => g), after.Select(r => r.ChartId).OrderBy(g => g));
    }

    [Fact]
    public async Task RecordingAScoreDropsThePlayerWithoutWaitingForTheBus()
    {
        var userId = await _seed.SeedUserAsync();
        var first = await _seed.SeedPhoenixChartAsync(20);
        var second = await _seed.SeedPhoenixChartAsync(20);
        var store = Store();
        var writer = Writer(store);
        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(first,
            PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));
        await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(second,
            PhoenixScore.From(970_000), PhoenixPlate.SuperbGame, false, RecordedAt));
        var after = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        Assert.Equal(new[] { first, second }.OrderBy(g => g), after.Select(r => r.ChartId).OrderBy(g => g));
    }

    [Fact]
    public async Task EvictingOneMixLeavesTheOther()
    {
        var userId = await _seed.SeedUserAsync();
        var phoenix = await _seed.SeedPhoenixChartAsync(20);
        var extra = await _seed.SeedPhoenixChartAsync(20);
        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(phoenix,
            PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var store = Store();
        await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(extra,
            PhoenixScore.From(960_000), PhoenixPlate.SuperbGame, false, RecordedAt));
        store.Evict(userId, MixEnum.Phoenix2);

        var held = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None);

        Assert.Equal(phoenix, Assert.Single(held).ChartId);
    }

    [Fact]
    public async Task AReadNamingMorePlayersThanOneCommandCanBindFindsEveryOneOfThem()
    {
        var first = await _seed.SeedUserAsync();
        var last = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        foreach (var userId in new[] { first, last })
            await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
                PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));
        var named = Enumerable.Range(0, 4_500).Select(_ => Guid.NewGuid()).Prepend(first).Append(last).ToArray();

        var rows = await Store().InLevelRange(MixEnum.Phoenix, named, ChartType.Single, 20, 20,
            CancellationToken.None);

        Assert.Equal(new[] { first, last }.OrderBy(g => g), rows.Select(r => r.UserId).OrderBy(g => g));
    }

    [Fact]
    public async Task APrivatePlayerIsMaskedAndSaysSo()
    {
        var userId = await _seed.SeedUserAsync("Hidden Player", false);
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var row = Assert.Single(await Store().InLevelRange(MixEnum.Phoenix, new[] { userId },
            ChartType.Single, 20, 20, CancellationToken.None));

        Assert.False(row.IsPublic);
        Assert.Equal("Anonymous", row.UserName.ToString());
    }

    [Fact]
    public async Task ABrokenRunNeverEntersEitherRead()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(410_000), null, true, RecordedAt));

        var store = Store();

        Assert.Empty(await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None));
        Assert.Empty(await store.OnCharts(MixEnum.Phoenix, new[] { userId }, new[] { chartId },
            CancellationToken.None));
    }

    [Fact]
    public async Task TheChartSetReadCrossesTypesAndLevelsTheBandReadWouldNotHold()
    {
        var userId = await _seed.SeedUserAsync();
        var singles = await _seed.SeedPhoenixChartAsync(21);
        var doubles = await _seed.SeedPhoenixChartAsync(24, "Double");
        var coop = await _seed.SeedPhoenixChartAsync(3, "CoOp");
        var writer = Writer();
        foreach (var chartId in new[] { singles, doubles, coop })
            await writer.UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
                PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var store = Store();
        var everything = await store.OnCharts(MixEnum.Phoenix, new[] { userId },
            new[] { singles, doubles, coop }, CancellationToken.None);
        var band = await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 21, 21,
            CancellationToken.None);

        Assert.Equal(new[] { singles, doubles, coop }.OrderBy(g => g),
            everything.Select(r => r.ChartId).OrderBy(g => g));
        Assert.Equal(singles, Assert.Single(band).ChartId);
    }

    [Fact]
    public async Task APlayerWithNothingIsAnAnswerRatherThanAnError()
    {
        var userId = await _seed.SeedUserAsync();
        await _seed.SeedPhoenixChartAsync(20);
        var store = Store();

        Assert.Empty(await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None));
        Assert.Empty(await store.InLevelRange(MixEnum.Phoenix, new[] { userId }, ChartType.Single, 20, 20,
            CancellationToken.None));
    }

    [Fact]
    public async Task WarmingTheMixAnswersForAPlayerNobodyHasAskedAbout()
    {
        var userId = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        await Writer().UpdateBestAttempt(MixEnum.Phoenix, userId, new RecordedPhoenixScore(chartId,
            PhoenixScore.From(950_000), PhoenixPlate.SuperbGame, false, RecordedAt));

        var store = Store();
        await store.Warm(MixEnum.Phoenix, CancellationToken.None);

        var read = Assert.Single(await store.InLevelRange(MixEnum.Phoenix, new[] { userId },
            ChartType.Single, 20, 20, CancellationToken.None));

        Assert.Equal(chartId, read.ChartId);
    }
}
