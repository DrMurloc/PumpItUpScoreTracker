using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class CutlineCalculator
{
    public const int BoardCapacity = 1000;

    public const int ChartsCounted = 50;

    public static readonly int[] TierLadder =
        Enumerable.Range(1, 10).Select(i => i * 100).Reverse()
            .Concat(Enumerable.Range(1, 9).Select(i => i * 10).Reverse())
            .Concat(Enumerable.Range(1, 9).Reverse())
            .ToArray();

    public static readonly (string Label, PhoenixLetterGrade Grade)[] Grades =
    {
        ("AAA", PhoenixLetterGrade.AAA),
        ("S", PhoenixLetterGrade.S),
        ("SS", PhoenixLetterGrade.SS),
        ("SSS", PhoenixLetterGrade.SSS)
    };

    public static decimal? ValueAtRank(IReadOnlyList<PlacementRow> orderedBoard, int rank)
    {
        return orderedBoard.Count >= rank ? orderedBoard[rank - 1].Score : null;
    }

    public static int? LevelFor(ScoringConfiguration scoring, ChartType chartType, PhoenixLetterGrade grade,
        decimal tierValue)
    {
        var perChart = (double)tierValue / ChartsCounted;
        foreach (var level in DifficultyLevel.All.OrderBy(l => (int)l))
            if (scoring.GetScore(chartType, level, grade.GetMinimumScoreFor(scoring.Mix), PhoenixPlate.SuperbGame) >=
                perChart)
                return level;

        return null;
    }
}
