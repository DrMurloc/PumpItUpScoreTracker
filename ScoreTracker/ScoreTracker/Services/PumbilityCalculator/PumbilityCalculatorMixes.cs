using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services.PumbilityCalculator;

public static class PumbilityCalculatorMixes
{
    public static readonly IReadOnlyList<MixEnum> All = new[] { MixEnum.Phoenix2, MixEnum.Phoenix };

    public const string Root = "/PumbilityCalculator";

    public static string PathFor(MixEnum mix)
    {
        return $"{Root}/{ChartSlugs.MixSlug(mix)}";
    }
}
