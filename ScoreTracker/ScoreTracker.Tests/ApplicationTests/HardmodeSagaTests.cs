using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class HardmodeSagaTests
{
    private static readonly DateTimeOffset At = new(2026, 9, 13, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Verifies", "HARDMODE-004")]
    public async Task ZeroesTheMixBeforeWritingSoALostScoreCannotLeaveAStaleTotal()
    {
        var chart = Qualifying(21, ChartType.Single);
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(new[] { chart }, new[] { (Guid.NewGuid(), chart, 970_000) }, ratings);

        await saga.Consume(Rebuilt());

        ratings.Verify(r => r.Clear(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        ratings.Verify(r => r.Save(MixEnum.Phoenix2,
            It.Is<IReadOnlyCollection<HardmodeRatingRow>>(rows => rows.Count == 1), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-002")]
    public async Task PricesOnlyQualifyingChartsIntoTheThreePools()
    {
        var single = Qualifying(21, ChartType.Single);
        var dbl = Qualifying(21, ChartType.Double);
        var offList = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).WithMix(MixEnum.Phoenix2).Build();
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(new[] { single, dbl, offList },
            new[] { (user, single, 970_000), (user, dbl, 960_000), (user, offList, 1_000_000) },
            ratings, qualifying: new[] { single, dbl });

        await saga.Consume(Rebuilt());

        ratings.Verify(r => r.Save(MixEnum.Phoenix2, It.Is<IReadOnlyCollection<HardmodeRatingRow>>(rows =>
                rows.Count == 1
                && rows.Single().Held == 2
                && rows.Single().Singles > 0
                && rows.Single().Doubles > 0
                && rows.Single().Combined > rows.Single().Singles),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-004")]
    public async Task AnEmptyListWritesNothing()
    {
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(Array.Empty<Chart>(), Array.Empty<(Guid, Chart, int)>(), ratings,
            qualifying: Array.Empty<Chart>());

        await saga.Consume(Rebuilt());

        ratings.Verify(r => r.Clear(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
        ratings.Verify(r => r.Save(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<HardmodeRatingRow>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-003")]
    public async Task ThePageReadsThePoolFromTheViewersOwnRecords()
    {
        var charts = Enumerable.Range(0, 3).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings, qualifying: charts,
            bests: charts.Select((c, i) => (c, 990_000 - i * 10_000)).ToArray());

        var page = await saga.Handle(new GetHardmodePageQuery(user, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(3, page.Pool.Count);
        Assert.Equal(3, page.Combined.Held);
        Assert.Equal(1, page.Pool[0].Place);
        Assert.True(page.Pool[0].Value > page.Pool[1].Value);
        Assert.Equal(3, page.QualifyingCharts);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-009")]
    public async Task ThePageRailsAskAPerChartValueAndReportThePoolsOwnAverage()
    {
        var charts = Enumerable.Range(0, 4).Select(_ => Qualifying(24, ChartType.Single)).ToArray();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings, qualifying: charts,
            bests: charts.Select(c => (c, 995_000)).ToArray());

        var page = await saga.Handle(new GetHardmodePageQuery(Guid.NewGuid(), MixEnum.Phoenix2),
            CancellationToken.None);

        var total = page.Rails.Single(r => r.Pool == ScoreTracker.Domain.Models.Titles.Phoenix2.PumbilityPool.Total);
        Assert.Equal(page.Combined.Total / 4, total.Average, 3);
        Assert.Equal(total.NextThreshold!.Value / 50d, total.Ask, 3);
        Assert.Null(total.Held);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-003")]
    public async Task ThePageIsEmptyBeforeTheCensusHasRun()
    {
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(Array.Empty<Chart>(), Array.Empty<(Guid, Chart, int)>(), ratings,
            qualifying: Array.Empty<Chart>());

        var page = await saga.Handle(new GetHardmodePageQuery(Guid.NewGuid(), MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Empty(page.Pool);
        Assert.Empty(page.Rails);
        Assert.Equal(0, page.QualifyingCharts);
        Assert.Equal(0, page.Combined.Total);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-002")]
    public async Task TheBoardTotalIsTheBestFiftyAndAgreesWithThePage()
    {
        var charts = Enumerable.Range(0, 60).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, charts.Select((c, i) => (user, c, 999_000 - i * 1_000)).ToArray(), ratings,
            qualifying: charts, bests: charts.Select((c, i) => (c, 999_000 - i * 1_000)).ToArray());
        var saved = Captured(ratings);

        await saga.Consume(Rebuilt());
        var page = await saga.Handle(new GetHardmodePageQuery(user, MixEnum.Phoenix2), CancellationToken.None);

        var row = Assert.Single(saved);
        Assert.Equal(50, row.Held);
        Assert.Equal(50, row.SinglesHeld);
        Assert.Equal(page.Combined.Total, row.Combined, 6);
        Assert.Equal(10, page.ScoredOutsidePool.Count);
        Assert.True(page.Pool.Sum(p => p.Value) + page.ScoredOutsidePool.Sum(p => p.Value) > row.Combined);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-002")]
    public async Task EachPoolCarriesItsOwnHeldCount()
    {
        var singles = Enumerable.Range(0, 60).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var doubles = Enumerable.Range(0, 12).Select(_ => Qualifying(21, ChartType.Double)).ToArray();
        var user = Guid.NewGuid();
        var all = singles.Concat(doubles).ToArray();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(all, all.Select((c, i) => (user, c, 999_000 - i * 500)).ToArray(), ratings,
            qualifying: all);
        var saved = Captured(ratings);

        await saga.Consume(Rebuilt());

        var row = Assert.Single(saved);
        Assert.Equal(50, row.Held);
        Assert.Equal(50, row.SinglesHeld);
        Assert.Equal(12, row.DoublesHeld);
        Assert.True(row.Combined >= row.Singles);
    }

    private static List<HardmodeRatingRow> Captured(Mock<IHardmodeRatingRepository> ratings)
    {
        var saved = new List<HardmodeRatingRow>();
        ratings.Setup(r => r.Save(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<HardmodeRatingRow>>(),
                It.IsAny<CancellationToken>()))
            .Callback((MixEnum _, IReadOnlyCollection<HardmodeRatingRow> rows, CancellationToken _) =>
                saved.AddRange(rows))
            .Returns(Task.CompletedTask);
        return saved;
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-004")]
    public async Task AnImportRepricesThatOneAccountAndClearsNothing()
    {
        var charts = Enumerable.Range(0, 3).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings, qualifying: charts,
            bests: charts.Select((c, i) => (c, 990_000 - i * 10_000)).ToArray());
        var saved = Captured(ratings);

        await saga.Handle(new HardmodeSaga.RepriceHardmodePool(user, MixEnum.Phoenix2),
            CancellationToken.None);

        var row = Assert.Single(saved);
        Assert.Equal(user, row.UserId);
        Assert.Equal(3, row.Held);
        Assert.True(row.Combined > 0);
        ratings.Verify(r => r.Clear(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-004")]
    public async Task AnImportBeforeTheFirstCensusWritesNothing()
    {
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(Array.Empty<Chart>(), Array.Empty<(Guid, Chart, int)>(), ratings,
            qualifying: Array.Empty<Chart>());

        await saga.Handle(new HardmodeSaga.RepriceHardmodePool(Guid.NewGuid(), MixEnum.Phoenix2),
            CancellationToken.None);

        ratings.Verify(r => r.Save(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<HardmodeRatingRow>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-004")]
    public async Task TheRepricedTotalIsTheSameNumberThePageShows()
    {
        var charts = Enumerable.Range(0, 60).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings, qualifying: charts,
            bests: charts.Select((c, i) => (c, 999_000 - i * 1_000)).ToArray());
        var saved = Captured(ratings);

        await saga.Handle(new HardmodeSaga.RepriceHardmodePool(user, MixEnum.Phoenix2),
            CancellationToken.None);
        var page = await saga.Handle(new GetHardmodePageQuery(user, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Equal(page.Combined.Total, Assert.Single(saved).Combined, 6);
        Assert.Equal(page.Combined.Held, Assert.Single(saved).Held);
    }

    [Fact]
    public async Task RepricingReportsTheMovementItWroteOverTheRowItReplaced()
    {
        var charts = Enumerable.Range(0, 3).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings, qualifying: charts,
            bests: charts.Select((c, i) => (c, 990_000 - i * 10_000)).ToArray(),
            before: new HardmodeRatingRow(user, 100, 100, 0, 1, 1, 0),
            standing: (7, 301));

        var result = await saga.Handle(new HardmodeSaga.RepriceHardmodePool(user, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(100, result.Combined.Old);
        Assert.True(result.Combined.New > result.Combined.Old);
        Assert.True(result.Combined.Gained);
        Assert.Equal(3, result.Combined.Held);
        Assert.Equal(7, result.Combined.Rank);
        Assert.Equal(301, result.Singles.Field);
        Assert.Equal(7, result.Doubles.Rank);
    }

    [Fact]
    public async Task OnAPoolShortOfFiftyAPlayBanksItsWholeValue()
    {
        var chart = Qualifying(21, ChartType.Single);
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(new[] { chart }, Array.Empty<(Guid, Chart, int)>(), ratings,
            qualifying: new[] { chart }, bests: new[] { (chart, 970_000) });

        var result = await saga.Handle(new HardmodeSaga.RepriceHardmodePool(user, MixEnum.Phoenix2,
                new[] { new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, true, null, 970_000, null, false) }),
            CancellationToken.None);

        var gain = Assert.Single(result.Gains);
        Assert.Equal(chart.Id, gain.Key);
        Assert.Equal(result.Combined.New, gain.Value, 6);
    }

    [Fact]
    public async Task TheWeeklySweepRepricesWithoutAttributingAnything()
    {
        var charts = Enumerable.Range(0, 3).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings, qualifying: charts,
            bests: charts.Select((c, i) => (c, 990_000 - i * 10_000)).ToArray());

        var result = await saga.Handle(new HardmodeSaga.RepriceHardmodePool(Guid.NewGuid(), MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Empty(result.Gains);
        Assert.True(result.Combined.New > 0);
    }

    [Fact]
    public async Task RanksAreSlotsInTheCombinedFiftyNotThePerTypeOnes()
    {
        var best = Qualifying(23, ChartType.Single);
        var middle = Qualifying(22, ChartType.Double);
        var worst = Qualifying(20, ChartType.Single);
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(new[] { best, middle, worst }, Array.Empty<(Guid, Chart, int)>(), ratings,
            qualifying: new[] { best, middle, worst },
            bests: new[] { (best, 990_000), (middle, 990_000), (worst, 990_000) });

        var result = await saga.Handle(new HardmodeSaga.RepriceHardmodePool(Guid.NewGuid(), MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(1, result.Ranks[best.Id]);
        Assert.Equal(2, result.Ranks[middle.Id]);
        Assert.Equal(3, result.Ranks[worst.Id]);
    }

    [Fact]
    public async Task AnAccountWithNoStatsRowAnnouncesNothingBecauseNothingWasStored()
    {
        var charts = Enumerable.Range(0, 3).Select(_ => Qualifying(21, ChartType.Single)).ToArray();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings, qualifying: charts,
            bests: charts.Select((c, i) => (c, 990_000 - i * 10_000)).ToArray(),
            before: null);

        var result = await saga.Handle(new HardmodeSaga.RepriceHardmodePool(Guid.NewGuid(), MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.False(result.Persisted);
        Assert.True(result.Combined.New > 0);
    }

    [Fact]
    public async Task AnExistingRowWithZeroesIsAGenuineFirstGain()
    {
        var chart = Qualifying(21, ChartType.Single);
        var user = Guid.NewGuid();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(new[] { chart }, Array.Empty<(Guid, Chart, int)>(), ratings,
            qualifying: new[] { chart }, bests: new[] { (chart, 970_000) },
            before: new HardmodeRatingRow(user, 0, 0, 0, 0, 0, 0));

        var result = await saga.Handle(new HardmodeSaga.RepriceHardmodePool(user, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.True(result.Persisted);
        Assert.True(result.Combined.Gained);
    }

    [Fact]
    public async Task ABatchBeforeTheFirstCensusAnnouncesNothing()
    {
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(Array.Empty<Chart>(), Array.Empty<(Guid, Chart, int)>(), ratings,
            qualifying: Array.Empty<Chart>());

        var result = await saga.Handle(new HardmodeSaga.RepriceHardmodePool(Guid.NewGuid(), MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(HardmodeSaga.HardmodeReprice.None, result);
        Assert.False(result.Combined.Gained);
    }

    private static Chart Qualifying(int level, ChartType type)
    {
        return new ChartBuilder().WithType(type).WithLevel(level).WithMix(MixEnum.Phoenix2).Build();
    }

    private static ConsumeContext<HardmodeChartsRebuiltEvent> Rebuilt()
    {
        var context = new Mock<ConsumeContext<HardmodeChartsRebuiltEvent>>();
        context.SetupGet(c => c.Message).Returns(new HardmodeChartsRebuiltEvent(MixEnum.Phoenix2, 1, 1));
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    public async Task TheStandingIsTheViewersOwnRowOnTheirOwnBoard()
    {
        var viewer = Guid.NewGuid();
        var charts = Enumerable.Range(0, 5)
            .Select(i => new ChartBuilder().WithLevel(21).WithType(ChartType.Single).WithMix(MixEnum.Phoenix2).Build())
            .ToArray();
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings);
        ratings.Setup(r => r.GetBoard(MixEnum.Phoenix2, null, viewer, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HardmodeBoardRecord(new[]
            {
                new HardmodeBoardRow(1, Guid.NewGuid(), 17779.1, 50),
                new HardmodeBoardRow(2, viewer, 11131.72, 34),
                new HardmodeBoardRow(3, Guid.NewGuid(), 2000, 4)
            }));

        var standing = await saga.Handle(new GetHardmodeStandingQuery(MixEnum.Phoenix2, viewer),
            CancellationToken.None);

        Assert.Equal(new HardmodeStandingRecord(11131.72, 34, 2, 3, 5), standing);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    public async Task AViewerWithNoHardmodeNumberGetsTheFieldAndNoPlace()
    {
        var viewer = Guid.NewGuid();
        var charts = new[] { new ChartBuilder().WithLevel(21).WithMix(MixEnum.Phoenix2).Build() };
        var ratings = new Mock<IHardmodeRatingRepository>();
        var saga = Build(charts, Array.Empty<(Guid, Chart, int)>(), ratings);
        ratings.Setup(r => r.GetBoard(MixEnum.Phoenix2, null, viewer, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HardmodeBoardRecord(new[] { new HardmodeBoardRow(1, Guid.NewGuid(), 900, 3) }));

        var standing = await saga.Handle(new GetHardmodeStandingQuery(MixEnum.Phoenix2, viewer),
            CancellationToken.None);

        Assert.Equal(new HardmodeStandingRecord(0, 0, null, 1, 1), standing);
    }

    private static HardmodeSaga Build(IReadOnlyCollection<Chart> charts,
        IReadOnlyCollection<(Guid UserId, Chart Chart, int Score)> scores,
        Mock<IHardmodeRatingRepository> ratings, IReadOnlyCollection<Chart>? qualifying = null,
        IReadOnlyCollection<(Chart Chart, int Score)>? bests = null,
        HardmodeRatingRow? before = null, (int Place, int Field)? standing = null)
    {
        ratings.Setup(r => r.Get(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(before);
        ratings.Setup(r => r.GetStanding(It.IsAny<MixEnum>(), It.IsAny<ChartType?>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(standing);
        var list = (qualifying ?? charts)
            .Select(c => new HardmodeChartEntry(c.Id, c.Type, (int)c.Level, 0, 0, 40, 10)).ToArray();
        var reader = new Mock<IHardmodeChartReader>();
        reader.Setup(r => r.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(list);

        var chartRepository = new Mock<IChartRepository>();
        chartRepository.Setup(r => r.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);

        var scoreReader = new Mock<IScoreReader>();
        scoreReader.Setup(s => s.GetScores(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
                It.IsAny<DifficultyLevel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType type, DifficultyLevel level, CancellationToken _) =>
                scores.Where(s => s.Chart.Type == type && s.Chart.Level == level)
                    .Select(s => (s.UserId, new RecordedPhoenixScore(s.Chart.Id, PhoenixScore.From(s.Score),
                        PhoenixPlate.MarvelousGame, false, At)))
                    .ToArray());
        scoreReader.Setup(s => s.GetBestScores(MixEnum.Phoenix2, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((bests ?? Array.Empty<(Chart, int)>())
                .Select(b => new RecordedPhoenixScore(b.Chart.Id, PhoenixScore.From(b.Score),
                    PhoenixPlate.MarvelousGame, false, At))
                .ToArray());

        ratings.Setup(r => r.GetBoard(It.IsAny<MixEnum>(), It.IsAny<ChartType?>(), It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(HardmodeBoardRecord.Empty);
        ratings.Setup(r => r.Clear(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        ratings.Setup(r => r.Save(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<HardmodeRatingRow>>(),
            It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        return new HardmodeSaga(ratings.Object, reader.Object, scoreReader.Object, chartRepository.Object,
            NullLogger<HardmodeSaga>.Instance);
    }
}
