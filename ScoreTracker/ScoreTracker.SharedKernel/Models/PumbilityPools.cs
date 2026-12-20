using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.SharedKernel.Models;

public static class PumbilityPools
{
    public static IReadOnlyList<ChartType> TypesOn(MixEnum mix)
    {
        return new[] { SinglesOn(mix), DoublesOn(mix) };
    }

    public static ChartType SinglesOn(MixEnum mix)
    {
        return ChartTypeCategory.Single.TypeOn(mix);
    }

    public static ChartType DoublesOn(MixEnum mix)
    {
        return ChartTypeCategory.Double.TypeOn(mix);
    }
}
