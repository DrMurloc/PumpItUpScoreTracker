using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.MixesLookedAt;

namespace ScoreTracker.Web.Components.ChartList;

public static class ListHead
{
    public static string DensityOf(Listed list)
    {
        return list == Listed.Songs ? "Density__Songs" : "Density__Charts";
    }

    public static ListOf InTheLibrary(Listed list)
    {
        return list == Listed.Songs ? ListOf.Songs : ListOf.Charts;
    }

    public static string TitleOfSongs(IStringLocalizer<App> L, MixEnum mix)
    {
        return L["{0} song list", mix.GetName()];
    }

    public static string DescriptionOfSongs(IStringLocalizer<App> L, MixEnum mix, int songs)
    {
        return L["{0} songs on {1}, with levels, step artists, BPM and each mix they were on.", songs.ToString("N0"), mix.GetName()];
    }

    public static string Title(IStringLocalizer<App> L, MixEnum mix)
    {
        return L["Charts on {0}", mix.GetName()];
    }

    public static string Title(IStringLocalizer<App> L, ShownList list)
    {
        if (list.Of == Listed.Songs) return list.Asked.Mixes is { } over ? L["{0} song list", MixesInWords.Of(over, L)] : TitleOfSongs(L, list.Mix);
        return list.Asked.Mixes is { } looked ? L["Charts on {0}", MixesInWords.Of(looked, L)] : Title(L, list.Mix);
    }

    public static string Description(IStringLocalizer<App> L, MixEnum mix, int charts)
    {
        return L["{0} charts on {1}, with levels, step artists, BPM and each mix they were on.", charts.ToString("N0"), mix.GetName()];
    }
}
