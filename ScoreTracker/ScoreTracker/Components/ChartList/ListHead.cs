using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.MixesLookedAt;

namespace ScoreTracker.Web.Components.ChartList;

public static class ListHead
{
    public static bool HasLooks(Listed list)
    {
        return list is Listed.Charts or Listed.Songs;
    }

    public static string DensityOf(Listed list)
    {
        return list == Listed.Songs ? "Density__Songs" : "Density__Charts";
    }

    public static ListOf InTheLibrary(Listed list)
    {
        return list switch
        {
            Listed.Songs => ListOf.Songs,
            Listed.SongArtists => ListOf.SongArtists,
            Listed.StepArtists => ListOf.StepArtists,
            _ => ListOf.Charts
        };
    }

    public static string NameOf(IStringLocalizer<App> L, Listed list)
    {
        return list switch
        {
            Listed.Songs => L["Songs"],
            Listed.SongArtists => L["Song Artists"],
            Listed.StepArtists => L["Charts: Step Artists"],
            Listed.Mixes => L["Mixes"],
            _ => L["Charts: Charts"]
        };
    }

    public static string TitleOfPeople(IStringLocalizer<App> L, Listed list, string where)
    {
        return list == Listed.SongArtists ? L["Song Artists on {0}", where] : L["Step Artists on {0}", where];
    }

    public static string DescriptionOfPeople(IStringLocalizer<App> L, Listed list, MixEnum mix, int people)
    {
        return list == Listed.SongArtists
            ? L["{0} song artists on {1}, with their songs and every mix they were on.", people.ToString("N0"), mix.GetName()]
            : L["{0} step artists on {1}, with the charts they made and their levels.", people.ToString("N0"), mix.GetName()];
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
        if (!HasLooks(list.Of)) return TitleOfPeople(L, list.Of, list.Asked.Mixes is { } there ? MixesInWords.Of(there, L) : list.Mix.GetName());
        if (list.Of == Listed.Songs) return list.Asked.Mixes is { } over ? L["{0} song list", MixesInWords.Of(over, L)] : TitleOfSongs(L, list.Mix);
        return list.Asked.Mixes is { } looked ? L["Charts on {0}", MixesInWords.Of(looked, L)] : Title(L, list.Mix);
    }

    public static string Description(IStringLocalizer<App> L, MixEnum mix, int charts)
    {
        return L["{0} charts on {1}, with levels, step artists, BPM and each mix they were on.", charts.ToString("N0"), mix.GetName()];
    }
}
