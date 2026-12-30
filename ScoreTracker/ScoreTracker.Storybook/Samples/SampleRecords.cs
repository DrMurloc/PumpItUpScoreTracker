using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Storybook;

public static class SampleRecords
{
    public const double AGreatCosts = 440.265;

    public static readonly ScoreEntry Mine = new(SampleGoals.Best, PhoenixPlate.MarvelousGame);
    public static readonly ScoreEntry Better = new(991_204, PhoenixPlate.SuperbGame);
    public static readonly ScoreEntry Perfect = new(PhoenixScore.Max);
    public static readonly ScoreEntry MyLetter = new(XXLetterGrade.A, 12_640_500);

    public static readonly GradeGoal Sss = SampleGoals.AfterAPass[0];

    private static readonly ScoringConfiguration _rules = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

    public static double WorthOf(Chart chart, ScoreEntry entry) => _rules.GetScore(chart, entry.Number!.Value, entry.Result.Plate ?? PhoenixPlate.RoughGame, entry.Result.IsBroken);

    public static GradeGoal? NextAfter(ScoreEntry entry)
    {
        if (entry.Result.IsBroken || entry.Number is not { } number || GradeProgress.Of(number, MixEnum.Phoenix2) is not { IsPerfectGame: false } progress) return null;
        return new GradeGoal("next", number + progress.PointsToNext) { Grade = progress.NextGrade, Greats = (int)Math.Ceiling(progress.PointsToNext / AGreatCosts) };
    }
}
