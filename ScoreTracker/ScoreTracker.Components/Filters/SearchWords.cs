using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal static class SearchWords
{
    public static string With(ListOf of, int count, bool isOnAnotherMix, IStringLocalizer l) => (of, isOnAnotherMix) switch
    {
        (ListOf.Songs, false) => l[count == 1 ? "{0} song with" : "{0} songs with"],
        (ListOf.Songs, true) => l[count == 1 ? "{0} song on {1} with" : "{0} songs on {1} with"],
        (ListOf.SongArtists, false) => l[count == 1 ? "{0} song artist called" : "{0} song artists called"],
        (ListOf.SongArtists, true) => l[count == 1 ? "{0} song artist on {1} called" : "{0} song artists on {1} called"],
        (ListOf.StepArtists, false) => l[count == 1 ? "{0} step artist called" : "{0} step artists called"],
        (ListOf.StepArtists, true) => l[count == 1 ? "{0} step artist on {1} called" : "{0} step artists on {1} called"],
        (_, true) => l[count == 1 ? "{0} chart on {1} with" : "{0} charts on {1} with"],
        _ => l[count == 1 ? "{0} chart with" : "{0} charts with"]
    };

    public static string Found(ListOf of, int count, IStringLocalizer l) => MixBarWords.Plain(of, count, l);

    public static string Hint(ListOf of, IStringLocalizer l) => of is ListOf.Charts or ListOf.Songs ? l["song, artist, S18"] : l["a name"];

    public static string Only(ListOf of, IStringLocalizer l) => of switch
    {
        ListOf.Songs => l["Only the songs with: {0}", Hint(of, l)],
        ListOf.SongArtists => l["Only the song artists with: {0}", Hint(of, l)],
        ListOf.StepArtists => l["Only the step artists with: {0}", Hint(of, l)],
        _ => l["Only the charts with: {0}", Hint(of, l)]
    };
}
