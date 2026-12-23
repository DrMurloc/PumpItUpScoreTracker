using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class CutlineCalculator
{
    public const int ChartsCounted = 50;

    private const int RowsAFullBoardMayMiss = 10;

    public static readonly (string Label, PhoenixLetterGrade Grade)[] Grades =
    {
        ("AAA", PhoenixLetterGrade.AAA),
        ("S", PhoenixLetterGrade.S),
        ("SS", PhoenixLetterGrade.SS),
        ("SSS", PhoenixLetterGrade.SSS)
    };

    public static int[] TierLadder(int depth)
    {
        return Enumerable.Range(1, depth)
            .Where(rank => rank % (rank switch { <= 10 => 1, <= 100 => 10, <= 1000 => 100, _ => 1000 }) == 0)
            .Reverse()
            .ToArray();
    }

    public static decimal? ValueAtRank(IReadOnlyList<PlacementRow> orderedBoard, int rank)
    {
        return orderedBoard.Count >= rank ? orderedBoard[rank - 1].Score : null;
    }

    public static bool IsFull(int rows, int depth)
    {
        return rows >= depth - RowsAFullBoardMayMiss;
    }

    public static decimal? EntryBar(IReadOnlyList<PlacementRow> orderedBoard, int depth)
    {
        return IsFull(orderedBoard.Count, depth)
            ? ValueAtRank(orderedBoard, Math.Min(orderedBoard.Count, depth))
            : null;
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
