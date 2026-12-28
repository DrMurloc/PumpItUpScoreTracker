using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

public static class LevelWords
{
    private const int MostInShort = 3;

    public static string Of(IReadOnlySet<Folder> levels, IReadOnlyCollection<Folder> all, IStringLocalizer l)
    {
        var stretches = LevelStretch.Of(levels, all).Select(stretch => Of(stretch, l)).ToArray();
        return stretches.Length switch
        {
            0 => l["Randomizer: any level"],
            1 => stretches[0],
            _ => l["{0} and {1}", string.Join(", ", stretches[..^1]), stretches[^1]]
        };
    }

    public static string InShort(IReadOnlySet<Folder> levels, IReadOnlyCollection<Folder> all, IStringLocalizer l) =>
        LevelStretch.Of(levels, all).Count > MostInShort ? l["Randomizer: {0} levels", levels.Count] : Of(levels, all, l);

    internal static string OfARow(ChartType type, IStringLocalizer l) => type switch
    {
        ChartType.Double => l["Doubles"],
        ChartType.HalfDouble => l["Library: Half-Doubles"],
        ChartType.CoOp => l["LevelMap: Co-op"],
        _ => l["Singles"]
    };

    private static string Of(LevelStretch stretch, IStringLocalizer l)
    {
        if (stretch.IsWhole) return OfARow(stretch.Type, l);
        var isCoOp = stretch.Type == ChartType.CoOp;
        string first = isCoOp ? l["Co-op ×{0}", stretch.First.Level ?? 0] : stretch.First.ToString();
        return stretch.First == stretch.Last ? first
            : stretch.ReachesTheTop ? $"{first}+"
            : isCoOp ? $"{first}–×{stretch.Last.Level}"
            : $"{first}–{stretch.Last}";
    }
}
