using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services.ScoreCalculator;

public static class ScoreCalculatorMixes
{
    public static readonly IReadOnlyList<MixEnum> All = new[] { MixEnum.Phoenix2, MixEnum.Phoenix };

    public const string Root = "/PhoenixCalculator";

    public static string PathFor(MixEnum mix)
    {
        return $"{Root}/{ChartSlugs.MixSlug(mix)}";
    }
}
