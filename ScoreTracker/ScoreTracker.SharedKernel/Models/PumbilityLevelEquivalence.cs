using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public static class PumbilityLevelEquivalence
{
    public static readonly PhoenixScore AnchorScore = 900_000;

    private static readonly int[] Levels = Enumerable.Range((int)DifficultyLevel.Min, (int)DifficultyLevel.Max)
        .ToArray();

    public static PhoenixLetterGrade AnchorGrade(MixEnum mix)
    {
        foreach (var grade in Enum.GetValues<PhoenixLetterGrade>())
            if (grade.GetMinimumScoreFor(mix) == AnchorScore)
                return grade;
        throw new InvalidOperationException($"No grade floor sits at {(int)AnchorScore:N0} on {mix}");
    }

    public static double ValueAt(ScoringConfiguration config, ChartType type, DifficultyLevel level,
        PhoenixLetterGrade grade)
    {
        return config.GetScore(type, level, grade.GetMinimumScoreFor(config.Mix), PhoenixPlate.RoughGame);
    }

    public static double EquivalentLevel(ScoringConfiguration config, ChartType type, double value)
    {
        var curve = AnchorCurve(config, type);
        if (curve.Length < 2)
            throw new InvalidOperationException($"{config.Mix} prices fewer than two levels for {type}");

        var i = 0;
        while (i < curve.Length - 2 && value > curve[i + 1].Value) i++;
        var (lowLevel, lowValue) = curve[i];
        var (highLevel, highValue) = curve[i + 1];
        return lowLevel + (value - lowValue) / (highValue - lowValue) * (highLevel - lowLevel);
    }

    public static double LevelsBought(ScoringConfiguration config, ChartType type, DifficultyLevel level,
        PhoenixLetterGrade grade)
    {
        return EquivalentLevel(config, type, ValueAt(config, type, level, grade)) - (int)level;
    }

    public static PhoenixLetterGrade? GradeMatchingNextLevel(ScoringConfiguration config, ChartType type,
        DifficultyLevel level)
    {
        if ((int)level >= (int)DifficultyLevel.Max) return null;
        var target = ValueAt(config, type, DifficultyLevel.From((int)level + 1), AnchorGrade(config.Mix));
        if (target <= 0) return null;
        foreach (var grade in Enum.GetValues<PhoenixLetterGrade>())
            if (ValueAt(config, type, level, grade) >= target)
                return grade;
        return null;
    }

    private static (int Level, double Value)[] AnchorCurve(ScoringConfiguration config, ChartType type)
    {
        var anchor = AnchorGrade(config.Mix);
        return Levels
            .Select(l => (Level: l, Value: ValueAt(config, type, DifficultyLevel.From(l), anchor)))
            .Where(p => p.Value > 0)
            .ToArray();
    }
}
