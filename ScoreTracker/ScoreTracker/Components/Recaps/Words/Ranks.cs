using System.Globalization;
using Microsoft.Extensions.Localization;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Recaps.Words;

public enum RankedAmong
{
    Players,
    Flags,
    Communities
}

public static class Ranks
{
    public static string RankOf(this IStringLocalizer<App> L, int place, RankedAmong among)
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        var rank = PlaceText.Ordinal(place, L);
        return (among, language) switch
        {
            (RankedAmong.Players, "fr") => $"N°\u00a0{place}",
            (RankedAmong.Players, "it") => $"N°{place}",
            (RankedAmong.Flags or RankedAmong.Communities, "es" or "it" or "pt") => rank.Replace('º', 'ª').Replace('°', 'ª'),
            (RankedAmong.Communities, "fr") => rank == "1er" ? "1re" : rank,
            _ => rank
        };
    }
}
