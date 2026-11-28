using ScoreTracker.EventCompetition.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts;

public static class MoMRules
{
    public static TimeSpan Window => MoMScoring.Window;

    public static readonly TimeSpan LengthBaseline = TimeSpan.FromMinutes(2);

    public static IReadOnlyList<int> Levels { get; } = DifficultyLevel.All.Select(l => (int)l).ToArray();

    public static int LevelValue(MixEnum mix, int level)
    {
        return MoMScoring.For(mix).LevelRatings[DifficultyLevel.From(level)];
    }

    public static int LevelBonus(int level)
    {
        return MoMScoring.LevelBonus.TryGetValue(level, out var bonus) ? bonus : 0;
    }

    public static double PerfectGameMultiplier(MixEnum mix)
    {
        return MoMScoring.For(mix).PgLetterGradeModifier;
    }

    public static double RegularPumbilityMultiplier(PhoenixLetterGrade grade)
    {
        return ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false).LetterGradeModifierFor(grade, ChartType.Double);
    }

    public static double RegularPerfectGameMultiplier =>
        ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false).PgLetterGradeModifier;

    public static IReadOnlyList<MoMGradeRow> GradeRows(MixEnum mix)
    {
        var scoring = MoMScoring.For(mix);
        return Enum.GetValues<PhoenixLetterGrade>()
            .Where(grade => grade >= PhoenixLetterGrade.A)
            .OrderBy(grade => grade)
            .Select(grade => new MoMGradeRow(grade, (int)grade.GetMinimumScoreFor(mix),
                scoring.LetterGradeModifierFor(grade, ChartType.Double)))
            .ToArray();
    }

    public static double MultiplierAt(MixEnum mix, PhoenixScore score)
    {
        var scoring = MoMScoring.For(mix);
        var level = DifficultyLevel.From(20);
        return scoring.GetScore(ChartType.Double, level, score, PhoenixPlate.RoughGame) / scoring.LevelRatings[level];
    }

    public static double BalancedLevel(int folderLevel, double? scoringLevel)
    {
        return MoMScoring.BalancedLevel(folderLevel, scoringLevel);
    }
}

[ExcludeFromCodeCoverage]
public sealed record MoMGradeRow(PhoenixLetterGrade Grade, int FromScore, double Multiplier);
