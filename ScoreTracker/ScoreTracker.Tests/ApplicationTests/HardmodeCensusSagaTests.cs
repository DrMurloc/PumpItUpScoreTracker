using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Messages;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.ChartIntelligence.Infrastructure;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class HardmodeCensusSagaTests
{
    private static readonly DateTimeOffset At = new(2026, 9, 13, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Verifies", "HMLIST-007")]
    public async Task WritesTheRarestChartsOfEveryFolderAndAnnouncesTheRebuild()
    {
        var charts = Folder(52, ChartType.Single, 21);
        var pool = FullPool(charts.Skip(2));
        var bus = new Mock<IBus>();
        var repository = new Mock<IHardmodeChartRepository>();
        var saga = Build(charts, new[] { (Guid.NewGuid(), pool) }, repository, bus);

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(MixEnum.Phoenix2,
            It.Is<IReadOnlyCollection<HardmodeChartRecord>>(written =>
                written.Count == 13
                && written.All(w => w.FolderSize == 52 && w.FolderCut == 13)
                && written.Take(2).All(w => w.Holders == 0 && w.Points == 0)
                && written.Skip(2).All(w => w.Holders == 1)),
            It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), At, It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(
            It.Is<HardmodeChartsRebuiltEvent>(e =>
                e.Mix == MixEnum.Phoenix2 && e.QualifyingCharts == 13 && e.PoolsCounted == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-003")]
    public async Task AChartHeldAtTheTopOfAPoolOutweighsOneHeldAtTheBottom()
    {
        var charts = Folder(51, ChartType.Single, 21);
        var pool = FullPool(charts.Take(50));
        var repository = new Mock<IHardmodeChartRepository>();
        var saga = Build(charts, new[] { (Guid.NewGuid(), pool) }, repository, new Mock<IBus>());

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(MixEnum.Phoenix2, It.Is<IReadOnlyCollection<HardmodeChartRecord>>(w =>
            w.First().Points == 0
            && w.Skip(1).First().Points == 2
            && w.All(r2 => r2.Holders <= 1)), It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), At, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-003")]
    public async Task ThreePoolsOfOnePlayerCountAsOneHolder()
    {
        var charts = Folder(60, ChartType.Single, 21);
        var pool = FullPool(charts.Take(50));
        var repository = new Mock<IHardmodeChartRepository>();
        var saga = Build(charts, new[] { (Guid.NewGuid(), pool) }, repository, new Mock<IBus>());

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(MixEnum.Phoenix2, It.Is<IReadOnlyCollection<HardmodeChartRecord>>(w =>
            w.All(x => x.Holders <= 1)), It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), At, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-002")]
    public async Task APartialPoolDoesNotVote()
    {
        var charts = Folder(8, ChartType.Single, 21);
        var repository = new Mock<IHardmodeChartRepository>();
        var bus = new Mock<IBus>();
        var saga = Build(charts, new[] { (Guid.NewGuid(), charts.Take(3).ToArray()) }, repository, bus);

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(),
            It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
        bus.Verify(b => b.Publish(It.IsAny<HardmodeChartsRebuiltEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-002")]
    public async Task BoardPlayersVoteAlongsideAccounts()
    {
        var charts = Folder(60, ChartType.Single, 21);
        var repository = new Mock<IHardmodeChartRepository>();
        var bus = new Mock<IBus>();
        var official = new[]
        {
            new OfficialPoolSlots(4242, null, charts.Take(50).Select(c => c.Id).ToArray())
        };
        var saga = Build(charts, Array.Empty<(Guid, Chart[])>(), repository, bus, official);

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        bus.Verify(b => b.Publish(It.Is<HardmodeChartsRebuiltEvent>(e => e.PoolsCounted == 1),
            It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(r => r.Replace(MixEnum.Phoenix2, It.Is<IReadOnlyCollection<HardmodeChartRecord>>(w =>
            w.Any(x => x.Holders == 1)), It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), At, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-008")]
    public async Task AMixWithNoCatalogWritesNothing()
    {
        var repository = new Mock<IHardmodeChartRepository>();
        var bus = new Mock<IBus>();
        var saga = Build(Array.Empty<Chart>(), Array.Empty<(Guid, Chart[])>(), repository, bus);

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(),
            It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-002")]
    public async Task ChartsPumbilityPricesAtZeroAreNotCandidates()
    {
        var scoring = Folder(60, ChartType.Single, 21);
        var free = Folder(12, ChartType.Single, 8);
        var repository = new Mock<IHardmodeChartRepository>();
        var saga = Build(scoring.Concat(free).ToArray(),
            new[] { (Guid.NewGuid(), FullPool(scoring)) }, repository, new Mock<IBus>());

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(MixEnum.Phoenix2,
            It.Is<IReadOnlyCollection<HardmodeChartRecord>>(rows =>
                rows.Count > 0 && rows.All(x => x.Level >= 10)),
            It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AFolderOfUnscorableChartsIsNotTakenWhole()
    {
        var free = Folder(40, ChartType.Single, 3);
        var real = Folder(60, ChartType.Single, 21);
        var repository = new Mock<IHardmodeChartRepository>();
        var saga = Build(free.Concat(real).ToArray(),
            new[] { (Guid.NewGuid(), FullPool(real)) }, repository, new Mock<IBus>());

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(MixEnum.Phoenix2,
            It.Is<IReadOnlyCollection<HardmodeChartRecord>>(rows => rows.Count == 15),
            It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-007")]
    public async Task WritesTheMostHeldEndBesideTheListInTheSameReplace()
    {
        var charts = Folder(52, ChartType.Single, 21);
        var pool = FullPool(charts.Skip(2));
        var repository = new Mock<IHardmodeChartRepository>();
        IReadOnlyCollection<HardmodeChartRecord>? hard = null;
        IReadOnlyCollection<HardmodeChartRecord>? mostHeld = null;
        var saga = Build(charts, new[] { (Guid.NewGuid(), pool) }, repository, new Mock<IBus>());
        repository.Setup(r => r.Replace(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(),
                It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), At, It.IsAny<CancellationToken>()))
            .Callback((MixEnum _, IReadOnlyCollection<HardmodeChartRecord> h,
                IReadOnlyCollection<HardmodeChartRecord> m, DateTimeOffset _, CancellationToken _) =>
            {
                hard = h;
                mostHeld = m;
            })
            .Returns(Task.CompletedTask);

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        Assert.NotNull(hard);
        Assert.NotNull(mostHeld);
        Assert.Equal(13, mostHeld!.Count);
        Assert.All(mostHeld, m => Assert.True(m.Holders == 1 && m.FolderSize == 52 && m.FolderCut == 13));
        Assert.Empty(mostHeld.Select(m => m.ChartId).Intersect(hard!.Select(h => h.ChartId)));
        var topSlots = pool.Take(15).Select(c => c.Id).ToHashSet();
        Assert.All(mostHeld, m => Assert.Contains(m.ChartId, topSlots));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-004")]
    public async Task FoldersBelowFourteenAreNotOfferedButTheirChartsStillFillPools()
    {
        var high = Folder(60, ChartType.Single, 21);
        var low = Folder(10, ChartType.Single, 13);
        var repository = new Mock<IHardmodeChartRepository>();
        var bus = new Mock<IBus>();
        var saga = Build(high.Concat(low).ToArray(),
            new[] { (Guid.NewGuid(), high.Take(45).Concat(low).ToArray()) }, repository, bus);

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        repository.Verify(r => r.Replace(MixEnum.Phoenix2,
            It.Is<IReadOnlyCollection<HardmodeChartRecord>>(rows =>
                rows.Count > 0 && rows.All(x => x.Level == 21)),
            It.Is<IReadOnlyCollection<HardmodeChartRecord>>(rows => rows.All(x => x.Level == 21)),
            At, It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(It.Is<HardmodeChartsRebuiltEvent>(e => e.PoolsCounted == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-009")]
    public async Task EvictsBothCachedListsBeforeAnnouncing()
    {
        var charts = Folder(52, ChartType.Single, 21);
        var cache = new MemoryCache(new MemoryCacheOptions());
        cache.Set(HardmodeChartReader.CacheKey(MixEnum.Phoenix2), "last week", TimeSpan.FromHours(1));
        cache.Set(HardmodeChartReader.MostHeldCacheKey(MixEnum.Phoenix2), "last week", TimeSpan.FromHours(1));
        var saga = Build(charts, new[] { (Guid.NewGuid(), FullPool(charts.Skip(2))) },
            new Mock<IHardmodeChartRepository>(), new Mock<IBus>(), cache: cache);

        await saga.Consume(Context(new RebuildHardmodeChartsCommand(MixEnum.Phoenix2)));

        Assert.False(cache.TryGetValue(HardmodeChartReader.CacheKey(MixEnum.Phoenix2), out _));
        Assert.False(cache.TryGetValue(HardmodeChartReader.MostHeldCacheKey(MixEnum.Phoenix2), out _));
    }

    private static Chart[] Folder(int count, ChartType type, int level)
    {
        return Enumerable.Range(0, count)
            .Select(i => new ChartBuilder().WithSongName($"Chart {i:000}").WithType(type).WithLevel(level)
                .WithMix(MixEnum.Phoenix2).Build())
            .ToArray();
    }

    private static Chart[] FullPool(IEnumerable<Chart> charts)
    {
        return charts.Take(50).ToArray();
    }

    private static HardmodeCensusSaga Build(IReadOnlyCollection<Chart> charts,
        IReadOnlyCollection<(Guid UserId, Chart[] Pool)> pools, Mock<IHardmodeChartRepository> repository,
        Mock<IBus> bus, IReadOnlyList<OfficialPoolSlots>? official = null, IMemoryCache? cache = null)
    {
        var chartRepository = new Mock<IChartRepository>();
        chartRepository.Setup(r => r.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);

        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(It.IsAny<MixEnum>(), It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType type, DifficultyLevel level, CancellationToken _) =>
                pools.SelectMany(p => p.Pool
                        .Where(c => c.Type == type && c.Level == level)
                        .Select((c, i) => (p.UserId, Record: new RecordedPhoenixScore(c.Id,
                            PhoenixScore.From(999_000 - i * 1_000), PhoenixPlate.MarvelousGame, false, At))))
                    .ToArray());

        var officialPools = new Mock<IOfficialPoolReader>();
        officialPools.Setup(p => p.GetFullPools(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(official ?? Array.Empty<OfficialPoolSlots>());

        var scoringLevels = new Mock<IChartScoringLevelRepository>();
        scoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());

        repository.Setup(r => r.Replace(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(),
            It.IsAny<IReadOnlyCollection<HardmodeChartRecord>>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        return new HardmodeCensusSaga(repository.Object, scores.Object, officialPools.Object,
            chartRepository.Object, scoringLevels.Object, FakeDateTime.At(At).Object, bus.Object,
            cache ?? new MemoryCache(new MemoryCacheOptions()), NullLogger<HardmodeCensusSaga>.Instance);
    }

    private static ConsumeContext<RebuildHardmodeChartsCommand> Context(RebuildHardmodeChartsCommand message)
    {
        var context = new Mock<ConsumeContext<RebuildHardmodeChartsCommand>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }
}
