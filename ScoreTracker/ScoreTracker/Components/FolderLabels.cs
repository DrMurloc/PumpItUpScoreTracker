using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components;

public static class FolderLabels
{
    public static string For(IStringLocalizer localizer, ChartTypeCategory category, MixEnum mix)
    {
        var types = category.TypesOn(mix);
        return types.Count == 1 && types[0] != category.HeadType()
            ? localizer[NameOf(types[0])]
            : localizer[NameOf(category)];
    }

    public static string WithLevel(IStringLocalizer localizer, ChartTypeCategory category, MixEnum mix, int level)
    {
        return category == ChartTypeCategory.CoOp
            ? $"{localizer["CoOp"]} ×{level}"
            : $"{ShortHandFor(category, mix)}{level}";
    }

    public static string ShortHandFor(ChartTypeCategory category, MixEnum mix)
    {
        var types = category.TypesOn(mix);
        return types.Count == 1 ? types[0].GetShortHand() : category.GetShortHand();
    }

    private static string NameOf(ChartTypeCategory category) => category switch
    {
        ChartTypeCategory.Single => "Singles",
        ChartTypeCategory.CoOp => "CoOp",
        _ => "Doubles"
    };

    private static string NameOf(ChartType type) => type switch
    {
        ChartType.HalfDouble => "H. DOUBLE",
        ChartType.SinglePerformance => "Single Performance",
        ChartType.DoublePerformance => "Double Performance",
        ChartType.Single => "Singles",
        ChartType.CoOp => "CoOp",
        _ => "Doubles"
    };
}
