using System.Text.RegularExpressions;

namespace ScoreTracker.Web.Components.Recaps.Words;

public static partial class TextFace
{
    public static double WidthOf(string text)
    {
        return RecapWords.WithoutMarks(text).EnumerateRunes().Sum(letter => letter.Value switch
        {
            (>= '\u2e80' and <= '\ua4cf') or (>= '\uac00' and <= '\ud7af') or (>= '\uff00' and <= '\uff60') => 1,
            >= '\u0400' and <= '\u04ff' => .58,
            'M' or 'W' or 'm' or 'w' or '@' or '%' => .62,
            'i' or 'j' or 'l' or 't' or 'f' or 'r' or 'I' or '1' or ' ' or '\u00a0' or '.' or ',' or ':' or ';' or '\'' or '|' or '!'
                or '(' or ')' or '-' => .27,
            >= 'A' and <= 'Z' => .465,
            _ => .43
        });
    }

    public static double RoomFor(string text)
    {
        return RecapWords.WithoutMarks(text).EnumerateRunes().Sum(letter => letter.Value switch
        {
            > '\u2e80' => 1,
            'i' or 'l' or 'j' or 't' or 'f' or 'I' or '.' or ',' or '\'' or '!' or '|' => .3,
            'm' or 'w' or 'M' or 'W' or '@' => .72,
            (>= 'A' and <= 'Z') or (>= '0' and <= '9') or (>= '\u0400' and <= '\u04ff') => .55,
            _ => .46
        });
    }

    public static string MayBreakBetweenItsParts(string name)
    {
        return BetweenTwoWordsInOne().Replace(name.Replace("_", $"_{RecapWords.LineMayEnd}"), $"$1{RecapWords.LineMayEnd}");
    }

    public static IReadOnlyList<string> PartsOf(string name)
    {
        return BetweenParts().Split(MayBreakBetweenItsParts(name));
    }

    [GeneratedRegex(@"(\p{Ll})(?=\p{Lu})", RegexOptions.None, 10_000)]
    private static partial Regex BetweenTwoWordsInOne();

    [GeneratedRegex(@"[\s\u200b]+", RegexOptions.None, 10_000)]
    private static partial Regex BetweenParts();
}
