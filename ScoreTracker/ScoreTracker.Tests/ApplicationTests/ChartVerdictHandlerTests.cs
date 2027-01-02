using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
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

public sealed class ChartVerdictHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 14, 9, 0, 0, TimeSpan.Zero);

    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<ITierListRepository> _tierLists = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IPlayerStatsReader> _playerStats = new();
    private readonly Mock<IMediator> _mediator = new();

    private ChartVerdictHandler BuildHandler()
    {
        return new ChartVerdictHandler(_charts.Object, _tierLists.Object, _scores.Object, _playerStats.Object,
            _mediator.Object, new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(Now).Object);
    }

    private void SetupWorld(Guid chartId)
    {
        var phoenixChart = new ChartBuilder().WithId(chartId).WithSongName("Baroque Virus")
            .WithType(ChartType.Double).WithLevel(20).WithOriginalMix(MixEnum.XX)
            .WithAddedIn("1.06.0", new DateOnly(2024, 1, 30), 60).Build();
        var xxChart = new ChartBuilder().WithId(chartId).WithSongName("Baroque Virus")
            .WithType(ChartType.Double).WithLevel(19).WithMix(MixEnum.XX).WithOriginalMix(MixEnum.XX).Build();
        _charts.Setup(c => c.GetChart(MixEnum.Phoenix, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(phoenixChart);
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Catalogs.Of(phoenixChart, xxChart));
        _charts.Setup(c => c.GetChartLetterGradeDifficulties(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartLetterGradeDifficulty>());
        _tierLists.Setup(t => t.GetAllEntries(MixEnum.Phoenix, It.Is<Name>(n => n.ToString() == "Pass Count"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SongTierListEntry("Pass Count", chartId, TierListCategory.VeryHard, 1) });
        _tierLists.Setup(t => t.GetAllEntries(MixEnum.Phoenix, It.Is<Name>(n => n.ToString() == "Scores"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SongTierListEntry("Scores", chartId, TierListCategory.Easy, 1) });
        var scorers = Enumerable.Range(1, 3)
            .Select(i => new Guid(i, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)).ToArray();
        _scores.Setup(s => s.GetChartScores(MixEnum.Phoenix, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new (Guid, RecordedPhoenixScore)[]
            {
                (scorers[0], new RecordedPhoenixScore(chartId, PhoenixScore.From(986_120), null, false, Now)),
                (scorers[1], new RecordedPhoenixScore(chartId, PhoenixScore.From(920_000), null, false, Now)),
                (scorers[2], new RecordedPhoenixScore(chartId, PhoenixScore.From(880_000), null, true, Now))
            });
        _playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerStatsRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartStepAnalysisQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStepAnalysisRecord(new[] { "sustained" },
                new Dictionary<string, decimal> { ["sustained"] = 0.5m }, 11m, null, null, null, null));
    }

    [Fact]
    [Trait("Verifies", "CSTATS-001")]
    [Trait("Verifies", "CSTATS-012")]
    public async Task HandleAssemblesTheEvidenceIntoFacets()
    {
        var chartId = Guid.NewGuid();
        SetupWorld(chartId);

        var facets = await BuildHandler().Handle(new GetChartVerdictQuery(chartId, MixEnum.Phoenix), CancellationToken.None);

        var passVsScore = facets.OfType<PassVsScoreVerdict>().Single();
        Assert.Equal(TierListCategory.VeryHard, passVsScore.PassTier);
        Assert.Equal(TierListCategory.Easy, passVsScore.ScoreTier);

        var history = facets.OfType<HistoryVerdict>().Single();
        Assert.Equal(MixEnum.XX, history.DebutMix);
        Assert.Equal(new[] { 19, 20 }, history.Levels.Select(l => l.Level).ToArray());
        Assert.Null(history.Levels[0].AddedIn);
        Assert.Equal("1.06.0", history.Levels[1].AddedIn?.Version);
        Assert.Equal(new DateOnly(2024, 1, 30), history.Levels[1].AddedIn?.ReleaseDate);
        Assert.Equal(new[] { ChartHistoryEventKind.Debuted, ChartHistoryEventKind.Rerated },
            history.Events.Select(e => e.Kind).ToArray());
        Assert.Equal((MixEnum.Phoenix, 20, 1, "1.06.0"),
            (history.Events[1].Mix, history.Events[1].Level, history.Events[1].Delta, history.Events[1].Stamp?.Version));

        var fingerprint = facets.OfType<StyleFingerprintVerdict>().Single();
        Assert.Equal("sustained", fingerprint.TopBadges.Single().Badge);
        Assert.Equal("Sustained", fingerprint.TopBadges.Single().DisplayName);

        var population = facets.OfType<PopulationVerdict>().Single();
        Assert.Equal(3, population.ScoresTracked);
        Assert.Equal(2 / 3.0, population.PassRate, 1e-9);
        Assert.Equal(2, population.PassesByGrade.Values.Sum());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, ParagonLevel.SS)]
    [InlineData(MixEnum.Phoenix2, ParagonLevel.SSS)]
    [Trait("Verifies", "CSTATS-011")]
    public async Task TheSteepestLetterStepIsTheOneOfTheMixAskedAbout(MixEnum mix, ParagonLevel steepest)
    {
        var chartId = Guid.NewGuid();
        SetupWorld(chartId);
        _charts.Setup(c => c.GetChart(mix, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartBuilder().WithId(chartId).WithMix(mix).Build());
        Climbs(MixEnum.Phoenix, 10, 60, 70);
        Climbs(MixEnum.Phoenix2, 10, 20, 70);

        var facets = await BuildHandler().Handle(new GetChartVerdictQuery(chartId, mix), CancellationToken.None);

        Assert.Equal(steepest, Assert.Single(facets.OfType<LetterWallVerdict>()).WallGrade);

        void Climbs(MixEnum on, double s, double ss, double sss)
        {
            _charts.Setup(c => c.GetChartLetterGradeDifficulties(on, It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new ChartLetterGradeDifficulty(chartId, new Dictionary<ParagonLevel, double>
                    {
                        [ParagonLevel.S] = s, [ParagonLevel.SS] = ss, [ParagonLevel.SSS] = sss
                    }, new Dictionary<ParagonLevel, double>())
                });
        }
    }

    [Fact]
    [Trait("Verifies", "CSTATS-015")]
    public async Task SecondCallServesFromTheCacheWithoutRereadingPorts()
    {
        var chartId = Guid.NewGuid();
        SetupWorld(chartId);
        var handler = BuildHandler();

        var first = await handler.Handle(new GetChartVerdictQuery(chartId, MixEnum.Phoenix), CancellationToken.None);
        var second = await handler.Handle(new GetChartVerdictQuery(chartId, MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(first.Count, second.Count);
        _charts.Verify(c => c.GetChart(MixEnum.Phoenix, chartId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
