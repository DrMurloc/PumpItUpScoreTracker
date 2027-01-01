using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.MixesLookedAt;

public static class MixesInWords
{
    public static string Of(IReadOnlyList<MixEnum> mixes, IStringLocalizer<App> L)
    {
        return mixes is [var mix] ? mix.GetShortName()
            : ChartListMixes.AreAll(mixes) ? L["Charts: All Mixes"]
            : ChartListMixes.AreNeighbors(mixes) ? L["{0} to {1}", mixes[0].GetShortName(), mixes[^1].GetShortName()]
            : L["{0} mixes", mixes.Count];
    }

    public static string? Beside(IReadOnlyList<MixEnum>? looked, IStringLocalizer<App> L)
    {
        return looked == null || ChartListMixes.AreAll(looked) ? null : Of(looked, L);
    }
}
