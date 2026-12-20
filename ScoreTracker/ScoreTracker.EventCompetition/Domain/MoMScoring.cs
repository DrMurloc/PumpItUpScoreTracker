using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Domain;

internal static class MoMScoring
{
    public static readonly TimeSpan Window = TimeSpan.FromHours(1) + TimeSpan.FromMinutes(45);

    public static readonly IReadOnlyDictionary<int, int> LevelBonus = new Dictionary<int, int>
    {
        [22] = 50, [23] = 150, [24] = 300, [25] = 500, [26] = 750, [27] = 1050, [28] = 1400, [29] = 1800
    };

    public static ScoringConfiguration For(MixEnum mix)
    {
        var scoring = ScoringConfiguration.PumbilityPlus;
        scoring.AdjustToTime = true;
        foreach (var (level, bonus) in LevelBonus) scoring.LevelRatings[DifficultyLevel.From(level)] += bonus;

        if (mix == MixEnum.Phoenix2)
        {
            scoring.Mix = MixEnum.Phoenix2;
            scoring.LetterGradeModifiers[PhoenixLetterGrade.APlus] = .70;
            scoring.LetterGradeModifiers[PhoenixLetterGrade.AA] = .80;
            scoring.LetterGradeModifiers[PhoenixLetterGrade.AAPlus] = .90;
            scoring.LetterGradeModifiers[PhoenixLetterGrade.AAAPlus] = 1.10;
        }

        return scoring;
    }

    public static ScoringConfiguration ForBoard(MixEnum mix, ChartType chartType)
    {
        var scoring = For(mix);
        foreach (var key in scoring.ChartTypeModifiers.Keys.ToArray())
        {
            if (key == chartType) continue;

            scoring.ChartTypeModifiers[key] = 0;
        }

        return scoring;
    }

    public static double BalancedLevel(int folderLevel, double? scoringLevel)
    {
        var floor = folderLevel + .5;
        return scoringLevel is { } level ? Math.Clamp(level, floor, folderLevel + 1.5) : floor;
    }
}
