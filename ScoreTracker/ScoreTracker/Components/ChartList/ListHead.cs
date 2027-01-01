using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.MixesLookedAt;

namespace ScoreTracker.Web.Components.ChartList;

public static class ListHead
{
    public static string Title(IStringLocalizer<App> L, MixEnum mix)
    {
        return L["Charts on {0}", mix.GetName()];
    }

    public static string Title(IStringLocalizer<App> L, ShownList list)
    {
        return list.Asked.Mixes is { } looked ? L["Charts on {0}", MixesInWords.Of(looked, L)] : Title(L, list.Mix);
    }

    public static string Description(IStringLocalizer<App> L, MixEnum mix, int charts)
    {
        return L["{0} charts on {1}, with levels, step artists, BPM and each mix they were on.", charts.ToString("N0"), mix.GetName()];
    }
}
