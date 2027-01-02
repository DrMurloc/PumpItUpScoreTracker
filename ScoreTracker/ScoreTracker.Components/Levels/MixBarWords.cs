using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal static class MixBarWords
{
    public const string Number = "{0}";

    public static string None(IStringLocalizer l) => l["no data yet"];

    public static string Plain(ListOf of, int count, IStringLocalizer l) => of switch
    {
        ListOf.Songs => l[count == 1 ? "Charts: {0} song" : "Charts: {0} songs"],
        ListOf.SongArtists => l[count == 1 ? "{0} song artist" : "{0} song artists"],
        ListOf.StepArtists => l[count == 1 ? "{0} step artist" : "{0} step artists"],
        _ => l[count == 1 ? "{0} chart" : "{0} charts"]
    };

    public static string Yours(ListOf of, int count, int? passed, IStringLocalizer l)
    {
        if (count == 0) return Nothing(of, l);
        if (passed != null) return l["Charts: {0} of {1} passed", Number, count.ToString("N0")];
        var words = of switch
        {
            ListOf.Songs => l[count == 1 ? "not played, {0} song" : "not played, {0} songs"],
            ListOf.SongArtists => l[count == 1 ? "not played, {0} song artist" : "not played, {0} song artists"],
            ListOf.StepArtists => l[count == 1 ? "not played, {0} step artist" : "not played, {0} step artists"],
            _ => l[count == 1 ? "not played, {0} chart" : "not played, {0} charts"]
        };
        return words.Value.Replace(Number, count.ToString("N0"));
    }

    public static string YoursInShort(ListOf of, int count, int? passed, IStringLocalizer l) =>
        count == 0 ? Nothing(of, l) : passed == null ? l["Charts: not played"] : l["{0} of {1}", Number, count.ToString("N0")];

    public static string YoursOnAll(IReadOnlyList<MixEnum> played, IStringLocalizer l) => played.Count switch
    {
        0 => l["nothing played yet"],
        1 => l["Only {0} so far", played[0].GetShortName()],
        _ => l["Since {0}, on {1} mixes", played[0].GetShortName(), played.Count]
    };

    private static string Nothing(ListOf of, IStringLocalizer l) => of switch
    {
        ListOf.Songs => l["no songs"],
        ListOf.SongArtists => l["no song artists"],
        ListOf.StepArtists => l["no step artists"],
        _ => l["no charts"]
    };
}
