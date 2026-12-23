using System;
using System.Linq;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class CutlineCalculatorTests
{
    private static readonly ScoringConfiguration Scoring =
        ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

    [Fact]
    [Trait("Verifies", "RANKINGS-013")]
    public void TheTierLadderIsEveryThousandThenEveryHundredThenEveryTenThenEverySeat()
    {
        var phoenix = new[]
        {
            1000, 900, 800, 700, 600, 500, 400, 300, 200, 100,
            90, 80, 70, 60, 50, 40, 30, 20, 10,
            9, 8, 7, 6, 5, 4, 3, 2, 1
        };

        Assert.Equal(phoenix, LadderOf(MixEnum.Phoenix));
        Assert.Equal(new[] { 7000, 6000, 5000, 4000, 3000, 2000 }.Concat(phoenix), LadderOf(MixEnum.Phoenix2));
        return;

        static int[] LadderOf(MixEnum mix) =>
            CutlineCalculator.TierLadder(MixProfiles.For(mix).OfficialRankingDepth!.Value);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-013")]
    public void ValueAtRankIsPositionalAndNullBeyondTheBoard()
    {
        var board = new[]
        {
            new PlacementRow(1, 11, 1, 20000m),
            new PlacementRow(1, 12, 1, 20000m),
            new PlacementRow(1, 13, 3, 18000m)
        };

        Assert.Equal(20000m, CutlineCalculator.ValueAtRank(board, 1));
        Assert.Equal(20000m, CutlineCalculator.ValueAtRank(board, 2));
        Assert.Equal(18000m, CutlineCalculator.ValueAtRank(board, 3));
        Assert.Null(CutlineCalculator.ValueAtRank(board, 4));
    }

    [Theory]
    [InlineData(6989, null)]
    [InlineData(6990, 6990)]
    [InlineData(6999, 6999)]
    [InlineData(7000, 7000)]
    [InlineData(7003, 7000)]
    [Trait("Verifies", "RANKINGS-014")]
    public void ABoardTenRowsShortIsStillFullAndItsLastRowIsTheEntryBar(int rows, int? entryPosition)
    {
        var board = Enumerable.Range(1, rows)
            .Select(place => new PlacementRow(1, place, place, 20000m - place))
            .ToArray();

        Assert.Equal(entryPosition != null, CutlineCalculator.IsFull(rows, 7000));
        Assert.Equal(20000m - entryPosition, CutlineCalculator.EntryBar(board, 7000));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-013")]
    public void LevelForMatchesTheGoldenFormulaExactly()
    {
        var tierValue = 12450.30m;
        foreach (var (_, grade) in CutlineCalculator.Grades)
        {
            var level = CutlineCalculator.LevelFor(Scoring, ChartType.Single, grade, tierValue);
            Assert.NotNull(level);
            var perChart = (double)tierValue / CutlineCalculator.ChartsCounted;
            Assert.True(Scoring.GetScore(ChartType.Single, DifficultyLevel.From(level!.Value),
                grade.GetMinimumScoreFor(Scoring.Mix), PhoenixPlate.SuperbGame) >= perChart);
            if (level.Value > (int)DifficultyLevel.All.Min(l => (int)l))
                Assert.True(Scoring.GetScore(ChartType.Single, DifficultyLevel.From(level.Value - 1),
                    grade.GetMinimumScoreFor(Scoring.Mix), PhoenixPlate.SuperbGame) < perChart);
        }
    }

    [Fact]
    public void HigherGradesNeedLowerLevels()
    {
        var tierValue = 14000m;
        var levels = CutlineCalculator.Grades
            .Select(g => CutlineCalculator.LevelFor(Scoring, ChartType.Single, g.Grade, tierValue))
            .ToArray();

        for (var i = 1; i < levels.Length; i++)
            Assert.True(levels[i] <= levels[i - 1],
                $"grade step {i} raised the level bar: {levels[i - 1]} → {levels[i]}");
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-013")]
    public void AnUnreachableTierReturnsNull()
    {
        var level = CutlineCalculator.LevelFor(Scoring, ChartType.Single, PhoenixLetterGrade.AAA, 99999m);

        Assert.Null(level);
    }

    [Fact]
    public void RisingTiersNeverLowerTheLevelBar()
    {
        var levels = new[] { 10000m, 14000m, 18000m }
            .Select(v => CutlineCalculator.LevelFor(Scoring, ChartType.Single, PhoenixLetterGrade.S, v))
            .ToArray();

        Assert.True(levels[0] <= levels[1] && levels[1] <= levels[2]);
    }
}
