using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.Weekly;

public static class MonthKeys
{
    public const string Combined = "Combined";

    public static string IdOf(ChartType? type) => type?.Category().ToString() ?? Combined;

    public static string NameOf(ChartType? type, IStringLocalizer<App> L) => type switch
    {
        ChartType.Single => L["Singles"],
        ChartType.Double => L["Doubles"],
        ChartType.HalfDouble => L["Weekly Charts: H. Doubles"],
        ChartType.CoOp => L["Recap: Co-op"],
        _ => L["Combined"]
    };
}
