using System.Text.RegularExpressions;

namespace ScoreTracker.Translations.Contracts;

public static class TranslationMarkers
{
    private static readonly Regex AnyMarker = new(@"⟦(·*)(\d+)⟧", RegexOptions.Compiled);

    private static readonly Regex LinkShaped = new(@"(?i)(https?://|www\.)", RegexOptions.Compiled);

    public static string Marker(int index, int level)
    {
        return $"⟦{new string('·', level)}{index}⟧";
    }

    public static int PickLevel(string text)
    {
        var level = 0;
        while (text.Contains($"⟦{new string('·', level)}", StringComparison.Ordinal)) level++;

        return level;
    }

    public static IReadOnlyList<string> MarkersIn(string text)
    {
        return AnyMarker.Matches(text).Select(m => m.Value).ToArray();
    }

    public static string? Violation(string source, string rendering)
    {
        var expected = MarkersIn(source);
        var actual = MarkersIn(rendering);

        if (actual.Count != expected.Count)
            return $"carried {actual.Count} markers where the source has {expected.Count}";

        var missing = expected.Except(actual).FirstOrDefault();
        if (missing != null) return $"lost marker {missing}";

        var counts = actual.GroupBy(m => m).FirstOrDefault(g => g.Count() != expected.Count(e => e == g.Key));
        if (counts != null) return $"repeated marker {counts.Key}";

        if (!ContainsLinkShapedText(source) && ContainsLinkShapedText(rendering))
            return "contains link-shaped text the source does not";

        return null;
    }

    public static bool ContainsLinkShapedText(string text)
    {
        return LinkShaped.IsMatch(text);
    }
}
