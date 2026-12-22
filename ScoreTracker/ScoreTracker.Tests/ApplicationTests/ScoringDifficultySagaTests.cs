using ScoreTracker.ChartIntelligence.Contracts.Messages;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Application;
using ScoreTracker.Tests.TestData;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.Application.Handlers;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ScoringDifficultySagaTests
{
    private static ScoringDifficultySaga Build(
        Mock<IChartRepository>? charts = null,
        Mock<IScoreReader>? scores = null,
        Mock<IPlayerStatsReader>? playerStats = null,
        Mock<IChartScoringLevelRepository>? scoringLevels = null)
    {
        if (charts is null)
        {
            charts = new Mock<IChartRepository>();
            charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                    It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Chart>());
        }

        if (scores is null)
        {
            scores = new Mock<IScoreReader>();
            scores.Setup(s => s.GetScores(MixEnum.Phoenix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<(Guid, RecordedPhoenixScore)>());
        }

        playerStats ??= new Mock<IPlayerStatsReader>();
        return new ScoringDifficultySaga(charts.Object, scores.Object, playerStats.Object,
            scoringLevels?.Object ?? new Mock<IChartScoringLevelRepository>().Object);
    }

    private static ConsumeContext<T> ContextOf<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    [Theory]
    [InlineData(new double[] { 1, 1, 1, 1 }, false, 0)]
    [InlineData(new double[] { 1, 2, 3, 4 }, false, 1.118033988749895)]
    public void StdDevReturnsExpectedPopulationDeviation(double[] values, bool asSample, double expected)
    {
        Assert.Equal(expected, ScoringDifficultySaga.StdDev(values, asSample), 6);
    }

    [Fact]
    public void StdDevAsSampleDiffersFromPopulation()
    {
        double[] values = { 1, 2, 3, 4, 5 };
        var population = ScoringDifficultySaga.StdDev(values, false);
        var sample = ScoringDifficultySaga.StdDev(values, true);
        Assert.True(sample > population);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-009")]
    public async Task CalculateChartLetterDifficultiesUpdatesNothingWhenNoChartsExist()
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        var saga = Build(charts: charts);

        await saga.Consume(ContextOf(new RecalculateChartLetterDifficultiesCommand()));

        charts.Verify(c => c.UpdateChartLetterDifficulties(It.IsAny<IEnumerable<ChartLetterGradeDifficulty>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-009")]
    [Trait("Verifies", "SCLVL-010")]
    public async Task APasserWithNoRatingsAddsNothingToAGradeAndStopsNoFolder()
    {
        var shared = new ChartBuilder().WithLevel(22).WithType(ChartType.Double).Build();
        var onlyTheirs = new ChartBuilder().WithLevel(22).WithType(ChartType.Double).Build();
        var folderAfter = new ChartBuilder().WithLevel(23).WithType(ChartType.Double).Build();
        var rated = Guid.NewGuid();
        var belowLevelFive = Guid.NewGuid();
        var noRatings = Guid.NewGuid();
        var passes = new Dictionary<Guid, Guid[]>
        {
            [shared.Id] = new[] { rated, belowLevelFive, noRatings },
            [onlyTheirs.Id] = new[] { noRatings },
            [folderAfter.Id] = new[] { rated }
        };
        var weights = new Dictionary<Guid, IDictionary<ParagonLevel, double>>();
        var all = new[] { shared, onlyTheirs, folderAfter };
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(MixEnum.Phoenix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? level, ChartType? type, IEnumerable<Guid>? _,
                CancellationToken _) => all.Where(c => c.Level == level && c.Type == type).ToArray());
        charts.Setup(c => c.UpdateChartLetterDifficulties(It.IsAny<IEnumerable<ChartLetterGradeDifficulty>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<ChartLetterGradeDifficulty>, CancellationToken>((folder, _) =>
            {
                foreach (var chart in folder) weights[chart.ChartId] = chart.WeightedSum;
            })
            .Returns(Task.CompletedTask);
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(MixEnum.Phoenix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType type, DifficultyLevel level, CancellationToken _) =>
                all.Where(c => c.Level == level && c.Type == type)
                    .SelectMany(c => passes[c.Id].Select(player => (player, new RecordedPhoenixScore(c.Id,
                        PhoenixScore.From(982000), null, false, DateTimeOffset.MinValue))))
                    .ToArray());
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { DoublesStats(rated, 20.5), DoublesStats(belowLevelFive, 4.0) });
        var saga = Build(charts: charts, scores: scores, playerStats: playerStats);

        await saga.Consume(ContextOf(new RecalculateChartLetterDifficultiesCommand()));

        Assert.Equal(1.5625, weights[shared.Id][ParagonLevel.SS], 6);
        Assert.Equal(0, weights[shared.Id][ParagonLevel.SSPlus]);
        Assert.Equal(0, weights[onlyTheirs.Id][ParagonLevel.SS]);
        Assert.Equal(1.953125, weights[folderAfter.Id][ParagonLevel.SS], 6);
    }

    private static PlayerStatsRecord DoublesStats(Guid userId, double doublesCompetitive)
    {
        return new PlayerStatsRecord(userId, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, doublesCompetitive, 1,
            doublesCompetitive);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-006")]
    public async Task CalculateScoringDifficultyDoesNotUpdateScoreLevelsWhenNoScoresExist()
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        var scoringLevels = new Mock<IChartScoringLevelRepository>();
        var saga = Build(charts: charts, scoringLevels: scoringLevels);

        await saga.Consume(ContextOf(new RecalculateScoringDifficultyCommand()));

        scoringLevels.Verify(c => c.SaveScoringLevel(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<double?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-008")]
    [Trait("Verifies", "CATALOG-018")]
    public async Task AnUnmeasuredChartScoresAtItsListedLevelAGhostToo()
    {
        var measured = new ChartBuilder().WithLevel(23).Build();
        var unmeasured = new ChartBuilder().WithLevel(21).Build();
        var ghost = new ChartBuilder().WithLevel(19).AsGhost().Build();
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetChartsWithGhosts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(),
                It.IsAny<ChartType?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { measured, unmeasured, ghost });
        var scoringLevels = new Mock<IChartScoringLevelRepository>();
        scoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [measured.Id] = 22.3 });

        var result = await Build(charts: charts, scoringLevels: scoringLevels)
            .Handle(new GetChartScoringLevelsQuery(), CancellationToken.None);

        Assert.Equal(22.3, result[measured.Id]);
        Assert.Equal(21, result[unmeasured.Id]);
        Assert.Equal(19, result[ghost.Id]);
    }
}
