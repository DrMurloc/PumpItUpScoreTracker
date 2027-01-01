using System.Text;
using System.Text.RegularExpressions;

namespace ScoreTracker.Catalog.Domain.Patches;

internal static partial class SongKey
{
    public static string Of(string name) => Letters(name, _ => true);

    public static string WithoutKorean(string name) => Letters(name, letter => !IsKorean(letter));

    public static bool IsAlike(string one, string other)
    {
        if (one.Length == 0 || other.Length == 0) return false;
        return one.Contains(other, StringComparison.Ordinal) || other.Contains(one, StringComparison.Ordinal) || Distance(one, other) <= MostLettersApart;
    }

    public static IReadOnlySet<string> NamedBy(string title)
    {
        return Groups().Matches(title).Select(group => WithoutKorean(group.Groups[1].Value)).Append(WithoutKorean(KoreanGroup().Replace(title, " "))).Where(key => key.Length > 0).ToHashSet();
    }

    public static bool Holds(string title, string key)
    {
        if (key.Length == 0) return false;
        var words = Words().Matches(title.Normalize(NormalizationForm.FormKC)).Select(word => WithoutKorean(word.Value)).Where(word => word.Length > 0).ToArray();
        for (var first = 0; first < words.Length; first++)
        {
            var held = "";
            for (var last = first; last < words.Length && held.Length < key.Length; last++) held += words[last];
            if (held == key) return true;
        }

        return false;
    }

    private const int MostLettersApart = 2;

    private static bool IsKorean(char letter) => letter is >= '\uac00' and <= '\ud7a3' or >= '\u3131' and <= '\u318e';

    private static string Letters(string name, Func<char, bool> counts)
    {
        var key = new StringBuilder(name.Length);
        foreach (var letter in name.Normalize(NormalizationForm.FormKC))
            if (char.IsLetterOrDigit(letter) && counts(letter)) key.Append(char.ToLowerInvariant(letter));
        return key.ToString();
    }

    private static int Distance(string one, string other)
    {
        var row = Enumerable.Range(0, other.Length + 1).ToArray();
        for (var i = 1; i <= one.Length; i++)
        {
            var (corner, left) = (row[0], i);
            row[0] = i;
            for (var j = 1; j <= other.Length; j++)
            {
                left = Math.Min(Math.Min(left, row[j]) + 1, corner + (one[i - 1] == other[j - 1] ? 0 : 1));
                (corner, row[j]) = (row[j], left);
            }
        }

        return row[^1];
    }

    [GeneratedRegex(@"\([^()]*[\uac00-\ud7a3\u3131-\u318e][^()]*\)")]
    private static partial Regex KoreanGroup();

    [GeneratedRegex(@"\(([^()]+)\)")]
    private static partial Regex Groups();

    [GeneratedRegex(@"[\p{L}\p{Nd}]+")]
    private static partial Regex Words();
}
