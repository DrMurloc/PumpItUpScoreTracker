using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal static class TowerInk
{
    public static string Of(ChartType type) => type.Category() switch
    {
        ChartTypeCategory.CoOp => "var(--type-coop)",
        ChartTypeCategory.Double => "var(--type-doubles)",
        _ => "var(--type-singles)"
    };
}
