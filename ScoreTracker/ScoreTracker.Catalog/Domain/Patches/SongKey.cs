using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Domain.Search;

namespace ScoreTracker.Catalog.Domain.Patches;

internal static partial class SongKey
{
    private const int MostLettersApart = 2;

    public static string Of(string name) => string.Concat(LettersIn(name));

    public static string WithoutKorean(string name) => Of(Korean().Replace(name, " "));

    public static bool IsAlike(string one, string other)
    {
        if (one.Length == 0 || other.Length == 0) return false;
        return one.Contains(other, StringComparison.Ordinal) || other.Contains(one, StringComparison.Ordinal) || Distance(one, other) <= MostLettersApart;
    }

    public static IReadOnlySet<string> NamedBy(string title)
    {
        return Group().Matches(title).Select(group => WithoutKorean(group.Groups[1].Value)).Append(WithoutKorean(KoreanGroup().Replace(title, " "))).Where(key => key.Length > 0).ToHashSet();
    }

    public static bool Holds(string title, string key)
    {
        var words = LettersIn(Korean().Replace(title, " ")).ToArray();
        return key.Length > 0 && Enumerable.Range(0, words.Length).Any(first => Enumerable.Range(1, words.Length - first).Any(count => string.Concat(words.Skip(first).Take(count)) == key));
    }

    private static IEnumerable<string> LettersIn(string name) => NameLetters.WordsOf(name).Select(word => word.Letters);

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

    [GeneratedRegex(@"[\uac00-\ud7a3\u3131-\u318e]+")]
    private static partial Regex Korean();

    [GeneratedRegex(@"\([^()]*[\uac00-\ud7a3\u3131-\u318e][^()]*\)")]
    private static partial Regex KoreanGroup();

    [GeneratedRegex(@"\(([^()]+)\)")]
    private static partial Regex Group();
}
