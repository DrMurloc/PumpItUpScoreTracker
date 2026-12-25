using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleTiers
{
    private static readonly string[] ByShare = ["Staple", "Strong", "Solid", "Average", "Modest", "Slim", "Poor"];

    private static readonly (string Name, TierColor Color)[] ByRating =
    [
        ("1+ Level Easier", TierColor.Overrated), ("Very Easy", TierColor.VeryEasy), ("Easy", TierColor.Easy), ("Medium", TierColor.Medium), ("Hard", TierColor.Hard), ("Very Hard", TierColor.VeryHard), ("1+ Level Harder", TierColor.Underrated)
    ];

    private static readonly double[] SinglesPassed = [.06, .09, .12, .14, .19, .22, .31, .34, .4, .43, .52, .55, .63, .7, .82, .9, .97, 1, 1, 1, 76 / 84.0, 57 / 73.0, 30 / 58.0, 11 / 37.0, 3 / 17.0, 1 / 6.0];

    private static readonly double[] DoublesPassed = [.05, .05, .08, .1, .16, .2, .24, .3, .33, .38, .44, .5, .57, .66, .78, .88, .95, 1, 1, .97, .86, .61, .34, .12, .04, 0, 0, 0, 0];

    private static readonly double[] CoOpPassed = [.71, .42, .2, 0];

    public static bool Has(Folder folder) => folder.Type switch
    {
        ChartType.CoOp => true,
        ChartType.Single => folder.Level is >= 20 and <= 26,
        _ => folder.Level is >= 20 and <= 23
    };

    public static double PassedOf(Folder folder) => folder.Level is not { } level ? 0
        : folder.Type switch { ChartType.CoOp => CoOpPassed[level - 2], ChartType.Single => SinglesPassed[level - 1], _ => DoublesPassed[level - 1] };

    public static string RankedBy(Folder folder, MixEnum mix) => mix == MixEnum.XX ? "community rating" : folder.Type == ChartType.CoOp ? "pass difficulty" : "PUMBILITY";

    public static string WhyNot(MixEnum mix) => mix == MixEnum.XX ? "Nobody has rated a chart in the grey ones." : "The grey ones are in none of your peers’ top 50s.";

    public static ChartGroup[] Of(Folder folder, MixEnum mix) => SampleScores.Tiers.Take(ByShare.Length)
        .Select((tier, at) => new ChartGroup(mix == MixEnum.XX ? ByRating[at].Name : ByShare[at], tier.Charts.Where(score => score.Chart.Type.Category() == folder.Type.Category() && score.Chart.Level == folder.Level)
            .Select(score => score.In(mix)).Select(item => item with { Chart = item.Chart with { Type = folder.Type } }).ToArray()) { Color = mix == MixEnum.XX ? ByRating[at].Color : tier.Color, Folds = false })
        .Where(group => group.Charts.Count > 0).ToArray();
}
