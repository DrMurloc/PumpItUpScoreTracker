using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleWorth
{
    private const int Steps = 6;

    private static readonly ScoringConfiguration Rules = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

    public static readonly IReadOnlyList<PhoenixLetterGrade> Grades = PhoenixLetterGradeHelperMethods.LadderFor(MixEnum.Phoenix2).Where(grade => grade >= PhoenixLetterGrade.A).OrderDescending().ToArray();

    public static readonly IReadOnlyList<int> Levels = [26, 25, 24, 23, 22, 21, 20];

    private static readonly double Least = Of(Levels[^1], Grades[^1]), Most = Of(Levels[0], Grades[0]);

    public static double Of(int level, PhoenixLetterGrade grade) => Math.Round(ScoringConfiguration.Phoenix2PricedBase(ChartType.Single, level) * Rules.LetterGradeModifierFor(grade, ChartType.Single), 2);

    public static int StepOf(double worth) => (int)Math.Round(Steps * (worth - Least) / (Most - Least));
}
