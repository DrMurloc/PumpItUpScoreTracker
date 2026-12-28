using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.ChartIntelligence.Contracts.Messages;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChartSimilaritySagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IChartScoringLevelRepository> _scoringLevels = new();
    private readonly Mock<IChartSimilarityRepository> _similarity = new();

    private ChartSimilaritySaga BuildSaga()
    {
        return new ChartSimilaritySaga(_charts.Object, _mediator.Object, _similarity.Object,
            _scoringLevels.Object, FakeDateTime.At(Now).Object);
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSimilarityEdge>>> RunOn(params Chart[] charts)
    {
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        var written = new Dictionary<Guid, IReadOnlyList<ChartSimilarityEdge>>();
        _similarity.Setup(s => s.ReplaceEdges(MixEnum.Phoenix,
                It.IsAny<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSimilarityEdge>>>(), Now,
                It.IsAny<CancellationToken>()))
            .Callback((MixEnum _, IReadOnlyDictionary<Guid, IReadOnlyList<ChartSimilarityEdge>> edges,
                DateTimeOffset _, CancellationToken _) =>
            {
                foreach (var (chartId, chartEdges) in edges) written.Add(chartId, chartEdges);
            })
            .Returns(Task.CompletedTask);

        await BuildSaga().Consume(Context());

        return written;
    }

    private void SetupScoringLevels(IDictionary<Guid, double>? levels = null)
    {
        _scoringLevels.Setup(s => s.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(levels ?? new Dictionary<Guid, double>());
    }

    private static ConsumeContext<RecalculateChartSimilarityCommand> Context(
        MixEnum mix = MixEnum.Phoenix)
    {
        var context = new Mock<ConsumeContext<RecalculateChartSimilarityCommand>>();
        context.SetupGet(c => c.Message).Returns(new RecalculateChartSimilarityCommand(mix));
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    private void SetupBadges(IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, double>> badges)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartBadgeCoverageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(badges);
    }

    private void SetupStepAnalyses(IReadOnlyDictionary<Guid, ChartStepAnalysisRecord> analyses)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartStepAnalysesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(analyses);
    }

    private static ChartStepAnalysisRecord Analysis(decimal nps, decimal? sustain = null, decimal? tension = null)
    {
        return new ChartStepAnalysisRecord(Array.Empty<string>(), new Dictionary<string, decimal>(),
            nps, sustain, tension, DifficultyPrediction: null, ExternalKey: null);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-017")]
    public async Task GetSimilarChartsReturnsStoredEdgesInStoredOrder()
    {
        var chartId = Guid.NewGuid();
        var first = new ChartSimilarityEdge(Guid.NewGuid(), 0.9, 1.0, 0.6,
            new[] { new SharedBadgeCoverage("bracket", 0.5) });
        var second = new ChartSimilarityEdge(Guid.NewGuid(), 0.7, 0.8, 0.5,
            Array.Empty<SharedBadgeCoverage>());
        _similarity.Setup(s => s.GetEdges(MixEnum.Phoenix, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { first, second });

        var result = await BuildSaga()
            .Handle(new GetSimilarChartsQuery(chartId), CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal(first.SimilarChartId, result[0].ChartId);
        Assert.Equal(0.9, result[0].Score);
        Assert.Equal(1.0, result[0].SkillScore);
        Assert.Equal(0.6, result[0].IntensityScore);
        var badge = Assert.Single(result[0].SharedBadges);
        Assert.Equal("bracket", badge.Badge);
        Assert.Equal(0.5, badge.Coverage);
        Assert.Equal(second.SimilarChartId, result[1].ChartId);
        Assert.Equal(0.8, result[1].SkillScore);
        Assert.Equal(0.5, result[1].IntensityScore);
        Assert.Empty(result[1].SharedBadges);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-001")]
    [Trait("Verifies", "SIMILAR-003")]
    public async Task ConsumeRebuildsEdgesWholesaleForEverySimilarityChartAndSkipsCoOp()
    {
        var chartA = new ChartBuilder().WithSongName("Song A").WithType(ChartType.Single).WithLevel(20).Build();
        var chartB = new ChartBuilder().WithSongName("Song B").WithType(ChartType.Single).WithLevel(20).Build();
        var coOp = new ChartBuilder().WithSongName("Song C").WithType(ChartType.CoOp).WithLevel(3).Build();
        SetupScoringLevels();
        SetupBadges(new Dictionary<Guid, IReadOnlyDictionary<string, double>>
        {
            [chartA.Id] = new Dictionary<string, double> { ["bracket"] = 1.0 },
            [chartB.Id] = new Dictionary<string, double> { ["bracket"] = 1.0 }
        });
        SetupStepAnalyses(new Dictionary<Guid, ChartStepAnalysisRecord>
        {
            [chartA.Id] = Analysis(10),
            [chartB.Id] = Analysis(10)
        });

        var written = await RunOn(chartA, chartB, coOp);

        Assert.Equal(new[] { chartA.Id, chartB.Id }.Order(), written.Keys.Order());
        Assert.Equal(chartB.Id, Assert.Single(written[chartA.Id]).SimilarChartId);
        Assert.Equal(chartA.Id, Assert.Single(written[chartB.Id]).SimilarChartId);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public async Task TheOrderTheChartsLoadInChangesNoScoreToTheLastDigit()
    {
        var charts = Enumerable.Range(0, 30).Select(i => new ChartBuilder().WithSongName($"Song {i}")
            .WithType(ChartType.Single).WithLevel(20).Build()).ToArray();
        SetupScoringLevels();
        SetupBadges(charts.ToDictionary(c => c.Id, _ =>
            (IReadOnlyDictionary<string, double>)new Dictionary<string, double> { ["bracket"] = 1.0 }));
        SetupStepAnalyses(charts.Select((c, i) => (c.Id, Nps: 7.1m + i * 0.37m))
            .ToDictionary(c => c.Id, c => Analysis(c.Nps)));

        var written = await RunOn(charts);
        var again = await RunOn(charts.Reverse().ToArray());

        Assert.All(charts, c => Assert.Equal(written[c.Id].Select(e => (e.SimilarChartId, e.Score, e.IntensityScore)),
            again[c.Id].Select(e => (e.SimilarChartId, e.Score, e.IntensityScore))));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public async Task TheSpikesAreTheTensionThatIsNotGrind()
    {
        var grind = new ChartBuilder().WithSongName("Grind").WithType(ChartType.Double).WithLevel(21).Build();
        var spikes = new ChartBuilder().WithSongName("Spikes").WithType(ChartType.Double).WithLevel(21).Build();
        SetupScoringLevels();
        SetupBadges(new Dictionary<Guid, IReadOnlyDictionary<string, double>>
        {
            [grind.Id] = new Dictionary<string, double> { ["bracket"] = 1.0 },
            [spikes.Id] = new Dictionary<string, double> { ["bracket"] = 1.0 }
        });
        SetupStepAnalyses(new Dictionary<Guid, ChartStepAnalysisRecord>
        {
            [grind.Id] = Analysis(10, sustain: 60, tension: 60),
            [spikes.Id] = Analysis(10, sustain: 0, tension: 60)
        });

        var written = await RunOn(grind, spikes);

        Assert.Equal(0.4152436465, Assert.Single(written[grind.Id]).IntensityScore, 1e-6);
    }

    private (Chart Anchor, Chart[] Targets) SetupLivePool()
    {
        var anchor = new ChartBuilder().WithSongName("Anchor").WithType(ChartType.Double).WithLevel(21)
            .WithStepArtist("SPHAM").Build();
        var nearby = new ChartBuilder().WithSongName("Nearby").WithType(ChartType.Double).WithLevel(22)
            .WithStepArtist("SPHAM").Build();
        var farUp = new ChartBuilder().WithSongName("Far Up").WithType(ChartType.Double).WithLevel(23)
            .WithStepArtist("NIMGO").Build();
        var farDown = new ChartBuilder().WithSongName("Far Down").WithType(ChartType.Double).WithLevel(20)
            .WithStepArtist("NIMGO").Build();
        var coOp = new ChartBuilder().WithSongName("Co-Op").WithType(ChartType.CoOp).WithLevel(3).Build();
        var all = new[] { anchor, nearby, farUp, farDown, coOp };
        SetupScoringLevels();
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(all);
        SetupBadges(all.ToDictionary(c => c.Id,
            c => (IReadOnlyDictionary<string, double>)new Dictionary<string, double> { ["bracket"] = 1.0 }));
        SetupStepAnalyses(all.ToDictionary(c => c.Id, _ => Analysis(10)));
        return (anchor, new[] { nearby, farUp, farDown });
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-012")]
    public async Task AFilteredSearchDefaultsToTheSameFolderReachTheGraphPrecalculates()
    {
        var (anchor, targets) = SetupLivePool();

        var result = await BuildSaga().Handle(new GetFilteredSimilarChartsQuery(anchor.Id),
            CancellationToken.None);

        var inReach = targets.Where(t => Math.Abs(t.Level - 21) <= 1).ToArray();
        Assert.Equal(inReach.Length, result.ChartsCompared);
        Assert.Equal(inReach.Select(t => t.Id).OrderBy(id => id),
            result.Matches.Select(m => m.ChartId).OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-012")]
    public async Task AFilteredSearchReachesOutsideThePrecalculatedWindowWhenAsked()
    {
        var (anchor, targets) = SetupLivePool();
        var onlyD23 = targets.Single(t => t.Level == 23);

        var result = await BuildSaga().Handle(
            new GetFilteredSimilarChartsQuery(anchor.Id, MinLevel: 23, MaxLevel: 23), CancellationToken.None);

        Assert.Equal(1, result.ChartsCompared);
        var match = Assert.Single(result.Matches);
        Assert.Equal(onlyD23.Id, match.ChartId);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-012")]
    public async Task AFilteredSearchReportsWhatItComparedEvenWhenItNarrowsToNothingWorthShowing()
    {
        var (anchor, targets) = SetupLivePool();
        var onlyD22 = targets.Single(t => t.Level == 22);

        var result = await BuildSaga().Handle(
            new GetFilteredSimilarChartsQuery(anchor.Id, MinLevel: 22, MaxLevel: 22), CancellationToken.None);

        Assert.Equal(1, result.ChartsCompared);
        Assert.Equal(onlyD22.Id, Assert.Single(result.Matches).ChartId);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-012")]
    public async Task AnUnmeasuredChartFiltersAtItsListedLevelRatherThanFallingOutOfTheRange()
    {
        var (anchor, targets) = SetupLivePool();
        var measured = targets.Single(t => t.Level == 22);
        SetupScoringLevels(new Dictionary<Guid, double> { [measured.Id] = 25.0 });

        var result = await BuildSaga().Handle(
            new GetFilteredSimilarChartsQuery(anchor.Id, MinScoringLevel: 19.5, MaxScoringLevel: 22.5),
            CancellationToken.None);

        Assert.Equal(targets.Where(t => t.Level == 20 && t.Id != measured.Id).Select(t => t.Id).OrderBy(id => id),
            result.Matches.Select(m => m.ChartId).OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-012")]
    public async Task AChartWithNoNpsCannotAnswerAnNpsFilter()
    {
        var (anchor, targets) = SetupLivePool();
        var fast = targets.Single(t => t.Level == 22);
        var silent = targets.Single(t => t.Level == 20);
        SetupStepAnalyses(new Dictionary<Guid, ChartStepAnalysisRecord>
        {
            [anchor.Id] = Analysis(10),
            [fast.Id] = Analysis(12)
        });

        var result = await BuildSaga().Handle(
            new GetFilteredSimilarChartsQuery(anchor.Id, MinNps: 11, MaxNps: 13), CancellationToken.None);

        Assert.Equal(1, result.ChartsCompared);
        Assert.Equal(fast.Id, Assert.Single(result.Matches).ChartId);
        Assert.DoesNotContain(result.Matches, m => m.ChartId == silent.Id);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-012")]
    public async Task AFilteredSearchOnAChartTheCrawlNeverCoveredComparesNothing()
    {
        var missing = new ChartBuilder().WithSongName("Ghost").WithType(ChartType.Double).WithLevel(21).Build();
        SetupScoringLevels();
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        SetupBadges(new Dictionary<Guid, IReadOnlyDictionary<string, double>>());
        SetupStepAnalyses(new Dictionary<Guid, ChartStepAnalysisRecord>());

        var result = await BuildSaga().Handle(new GetFilteredSimilarChartsQuery(missing.Id),
            CancellationToken.None);

        Assert.Equal(0, result.ChartsCompared);
        Assert.Empty(result.Matches);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-014")]
    public async Task TheLeastSimilarChartsAreWorstFirstRatherThanBest()
    {
        var anchor = new ChartBuilder().WithSongName("Anchor").WithType(ChartType.Double).WithLevel(21).Build();
        var alike = new ChartBuilder().WithSongName("Alike").WithType(ChartType.Double).WithLevel(21).Build();
        var middling = new ChartBuilder().WithSongName("Middling").WithType(ChartType.Double).WithLevel(21).Build();
        var opposite = new ChartBuilder().WithSongName("Opposite").WithType(ChartType.Double).WithLevel(21).Build();
        var all = new[] { anchor, alike, middling, opposite };
        SetupScoringLevels();
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(all);
        SetupBadges(new Dictionary<Guid, IReadOnlyDictionary<string, double>>
        {
            [anchor.Id] = new Dictionary<string, double> { ["bracket"] = 1.0 },
            [alike.Id] = new Dictionary<string, double> { ["bracket"] = 0.9 },
            [middling.Id] = new Dictionary<string, double> { ["bracket"] = 0.4, ["twist_90"] = 0.6 },
            [opposite.Id] = new Dictionary<string, double> { ["twist_90"] = 1.0 }
        });
        SetupStepAnalyses(all.ToDictionary(c => c.Id, _ => Analysis(10)));

        var result = await BuildSaga().Handle(new GetLeastSimilarChartsQuery(anchor.Id), CancellationToken.None);

        Assert.Equal(new[] { opposite.Id, middling.Id, alike.Id }, result.Select(r => r.ChartId));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-014")]
    public async Task TheLeastSimilarChartsRespectTheScoringLevelHalfOfTheReachToo()
    {
        var anchor = new ChartBuilder().WithSongName("Anchor").WithType(ChartType.Double).WithLevel(21).Build();
        var comparable = new ChartBuilder().WithSongName("Comparable").WithType(ChartType.Double).WithLevel(21)
            .Build();
        var outOfReach = new ChartBuilder().WithSongName("Out Of Reach").WithType(ChartType.Double).WithLevel(21)
            .Build();
        var all = new[] { anchor, comparable, outOfReach };
        SetupScoringLevels(new Dictionary<Guid, double>
        {
            [anchor.Id] = 21.0, [comparable.Id] = 21.5, [outOfReach.Id] = 25.0
        });
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(all);
        SetupBadges(new Dictionary<Guid, IReadOnlyDictionary<string, double>>
        {
            [anchor.Id] = new Dictionary<string, double> { ["bracket"] = 1.0 },
            [comparable.Id] = new Dictionary<string, double> { ["bracket"] = 0.9 },
            [outOfReach.Id] = new Dictionary<string, double> { ["twist_90"] = 1.0 }
        });
        SetupStepAnalyses(all.ToDictionary(c => c.Id, _ => Analysis(10)));

        var result = await BuildSaga().Handle(new GetLeastSimilarChartsQuery(anchor.Id), CancellationToken.None);

        Assert.Equal(comparable.Id, Assert.Single(result).ChartId);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-014")]
    public async Task TheLeastSimilarChartsStopAtTheCountAsked()
    {
        var (anchor, _) = SetupLivePool();

        var result = await BuildSaga().Handle(new GetLeastSimilarChartsQuery(anchor.Id, Count: 1),
            CancellationToken.None);

        Assert.Single(result);
    }

    [Fact]
    public async Task TheLeastSimilarChartsAreEmptyForAChartTheCrawlNeverCovered()
    {
        var missing = new ChartBuilder().WithSongName("Ghost").WithType(ChartType.Double).WithLevel(21).Build();
        SetupScoringLevels();
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        SetupBadges(new Dictionary<Guid, IReadOnlyDictionary<string, double>>());
        SetupStepAnalyses(new Dictionary<Guid, ChartStepAnalysisRecord>());

        Assert.Empty(await BuildSaga().Handle(new GetLeastSimilarChartsQuery(missing.Id), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-001")]
    public async Task ConsumeWritesEmptyEdgeSetsForChartsTheCrawlNeverCovered()
    {
        var chartA = new ChartBuilder().WithSongName("Song A").WithType(ChartType.Double).WithLevel(15).Build();
        var chartB = new ChartBuilder().WithSongName("Song B").WithType(ChartType.Double).WithLevel(15).Build();
        SetupScoringLevels();
        SetupBadges(new Dictionary<Guid, IReadOnlyDictionary<string, double>>());
        SetupStepAnalyses(new Dictionary<Guid, ChartStepAnalysisRecord>());

        var written = await RunOn(chartA, chartB);

        Assert.Equal(new[] { chartA.Id, chartB.Id }.Order(), written.Keys.Order());
        Assert.All(written.Values, Assert.Empty);
    }
}
