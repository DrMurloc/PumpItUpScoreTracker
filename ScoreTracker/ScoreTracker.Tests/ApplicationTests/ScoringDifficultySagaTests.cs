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

        await saga.Consume(ContextOf(new RecalculateChartLetterDifficultiesCommand(MixEnum.Phoenix)));

        charts.Verify(c => c.UpdateChartLetterDifficulties(It.IsAny<MixEnum>(),
                It.IsAny<IEnumerable<ChartLetterGradeDifficulty>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-009")]
    [Trait("Verifies", "SCLVL-013")]
    public async Task EachMixsRunWorksOutItsOwnDifficultyByLetterOfTheChartsOnBoth()
    {
        var (passedOnPhoenix, passedOnPhoenix2, player) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var kept = new Dictionary<MixEnum, ChartLetterGradeDifficulty[]>();
        var charts = new Mock<IChartRepository>();
        var scores = new Mock<IScoreReader>();
        var playerStats = new Mock<IPlayerStatsReader>();
        foreach (var (mix, passed) in new[] { (MixEnum.Phoenix, passedOnPhoenix), (MixEnum.Phoenix2, passedOnPhoenix2) })
        {
            charts.Setup(c => c.GetCharts(mix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), null,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum _, DifficultyLevel? level, ChartType? type, IEnumerable<Guid>? _, CancellationToken _) =>
                    level == 20 && type == ChartType.Single
                        ? new[] { passedOnPhoenix, passedOnPhoenix2 }
                            .Select(id => new ChartBuilder().WithId(id).WithMix(mix).WithLevel(20).Build()).ToArray()
                        : Array.Empty<Chart>());
            scores.Setup(s => s.GetScores(mix, ChartType.Single, DifficultyLevel.From(20), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { (player, new RecordedPhoenixScore(passed, 990_000, null, false, DateTimeOffset.MinValue)) });
            playerStats.Setup(p => p.GetStats(mix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { Stats(player, 20.5) });
            charts.Setup(c => c.UpdateChartLetterDifficulties(mix, It.IsAny<IEnumerable<ChartLetterGradeDifficulty>>(),
                    It.IsAny<CancellationToken>()))
                .Callback((MixEnum _, IEnumerable<ChartLetterGradeDifficulty> worked, CancellationToken _) =>
                    kept[mix] = worked.ToArray())
                .Returns(Task.CompletedTask);
            charts.Setup(c => c.GetChartLetterGradeDifficulties(mix, It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => kept[mix]);
        }

        var saga = Build(charts, scores, playerStats);

        await saga.Consume(ContextOf(new RecalculateChartLetterDifficultiesCommand(MixEnum.Phoenix)));
        await saga.Consume(ContextOf(new RecalculateChartLetterDifficultiesCommand(MixEnum.Phoenix2)));

        async Task<(double, double)> OnS(MixEnum mix)
        {
            var found = await saga.Handle(
                new GetChartLetterDifficultiesQuery(mix, [passedOnPhoenix, passedOnPhoenix2]), CancellationToken.None);
            return (found[passedOnPhoenix][ParagonLevel.S], found[passedOnPhoenix2][ParagonLevel.S]);
        }

        Assert.Equal((50, 0), await OnS(MixEnum.Phoenix));
        Assert.Equal((0, 50), await OnS(MixEnum.Phoenix2));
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

    private sealed record NightlyRun(ScoringDifficultySaga Saga, IReadOnlyDictionary<Guid, double> Kept);

    private static async Task<NightlyRun> RunScoringDifficulty(MixEnum mix, Dictionary<Guid, double> kept,
        params (Chart Chart, double CompetitiveLevel, int Score)[] bests)
    {
        var played = bests.Select(b => (b.Chart, b.CompetitiveLevel, UserId: Guid.NewGuid(),
            Record: new RecordedPhoenixScore(b.Chart.Id, b.Score, null, false, DateTimeOffset.MinValue))).ToArray();
        var onTheMix = bests.Select(b => b.Chart).DistinctBy(c => c.Id).ToArray();
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(mix, null, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(onTheMix);
        charts.Setup(c => c.GetChartsWithGhosts(mix, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(onTheMix);
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetScores(mix, It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, ChartType type, DifficultyLevel level, CancellationToken _) =>
                played.Where(p => p.Chart.Type == type && p.Chart.Level == level)
                    .Select(p => (p.UserId, p.Record)).ToArray());
        var playerStats = new Mock<IPlayerStatsReader>();
        playerStats.Setup(p => p.GetStats(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Guid userId, CancellationToken _) =>
                Stats(userId, played.Single(p => p.UserId == userId).CompetitiveLevel));
        var scoringLevels = new Mock<IChartScoringLevelRepository>();
        scoringLevels.Setup(s => s.GetScoringLevels(mix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Dictionary<Guid, double>(kept));
        scoringLevels.Setup(s => s.SaveScoringLevel(mix, It.IsAny<Guid>(), It.IsAny<double?>(),
                It.IsAny<CancellationToken>()))
            .Callback((MixEnum _, Guid chartId, double? level, CancellationToken _) =>
            {
                if (level is { } measured) kept[chartId] = measured;
                else kept.Remove(chartId);
            })
            .Returns(Task.CompletedTask);
        var saga = Build(charts, scores, playerStats, scoringLevels);

        await saga.Consume(ContextOf(new RecalculateScoringDifficultyCommand(mix)));

        return new NightlyRun(saga, kept);
    }

    private static PlayerStatsRecord Stats(Guid userId, double competitiveLevel)
    {
        return new PlayerStatsRecord(userId, TotalRating: 0, HighestLevel: 1, ClearCount: 0,
            CoOpRating: 0, CoOpScore: 0, SkillRating: 0, SkillScore: 0, SkillLevel: 0,
            SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0, DoublesRating: 0, DoublesScore: 0,
            DoublesLevel: 0, CompetitiveLevel: competitiveLevel, SinglesCompetitiveLevel: competitiveLevel,
            DoublesCompetitiveLevel: competitiveLevel);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "SCLVL-004")]
    [Trait("Verifies", "SCLVL-006")]
    [Trait("Verifies", "SCLVL-008")]
    public async Task AChartWhosePlayersHaveMovedOnLosesItsScoringLevelAndReadsAsItsListedOne(MixEnum mix)
    {
        var measured = new ChartBuilder().WithMix(mix).WithLevel(17).Build();
        var outgrown = new ChartBuilder().WithMix(mix).WithLevel(17).Build();

        var run = await RunScoringDifficulty(mix, new Dictionary<Guid, double> { [outgrown.Id] = 17.4 },
            (measured, 17.5, 950000), (outgrown, 19.0, 980000), (outgrown, 23.5, 999000));

        Assert.Equal(new[] { measured.Id }, run.Kept.Keys);
        var read = await run.Saga.Handle(new GetChartScoringLevelsQuery(mix), CancellationToken.None);
        Assert.Equal(17, read[outgrown.Id]);
    }

    [Theory]
    [InlineData(16.49, false)]
    [InlineData(16.5, true)]
    [InlineData(18.5, true)]
    [InlineData(18.51, false)]
    [Trait("Verifies", "SCLVL-004")]
    public async Task AnS17IsMeasuredOnceAPlayerFromHalfALevelBelowToALevelAndAHalfAboveHasAScoreOnIt(
        double competitiveLevel, bool isMeasured)
    {
        var folderMate = new ChartBuilder().WithLevel(17).Build();
        var chart = new ChartBuilder().WithLevel(17).Build();

        var run = await RunScoringDifficulty(MixEnum.Phoenix, new Dictionary<Guid, double>(),
            (folderMate, 17.5, 950000), (chart, competitiveLevel, 960000));

        Assert.Equal(isMeasured, run.Kept.ContainsKey(chart.Id));
    }

    [Fact]
    [Trait("Verifies", "SCLVL-005")]
    public async Task AScoringLevelIsReadAgainstTheMeasuredChartsAlone()
    {
        var likeItsFolder = new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build();
        var likeAHarderLevel = new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build();
        var easier = new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build();
        var oneLevelUp = new ChartBuilder().WithType(ChartType.Double).WithLevel(21).Build();
        var outgrown = new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build();

        var run = await RunScoringDifficulty(MixEnum.Phoenix, new Dictionary<Guid, double>(),
            (likeItsFolder, 20.5, 930000), (likeAHarderLevel, 20.5, 915000), (easier, 20.5, 945000),
            (oneLevelUp, 20.5, 905000), (outgrown, 25.0, 999999));

        Assert.Equal(20.5, run.Kept[likeItsFolder.Id], 6);
        Assert.Equal(21.1, run.Kept[likeAHarderLevel.Id], 6);
        Assert.DoesNotContain(outgrown.Id, run.Kept.Keys);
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
