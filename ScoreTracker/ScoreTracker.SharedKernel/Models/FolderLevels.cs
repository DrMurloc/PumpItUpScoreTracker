using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public static class FolderLevels
{
    public const int MaxSingleLevel = 26;

    public static (int Min, int Max) Range(ChartTypeCategory category) => category switch
    {
        ChartTypeCategory.CoOp => (2, 5),
        ChartTypeCategory.Single => (1, MaxSingleLevel),
        _ => (1, DifficultyLevel.Max)
    };

    public static IEnumerable<int> LevelsFor(ChartTypeCategory category)
    {
        var (min, max) = Range(category);
        return Enumerable.Range(min, max - min + 1);
    }
}
