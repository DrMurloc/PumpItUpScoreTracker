using System.Globalization;
using System.Text;

namespace ScoreTracker.Catalog.Domain.Pql;

internal static class PqlText
{
    private static readonly IReadOnlyDictionary<char, char> OtherShapes = new Dictionary<char, string>
        {
            ['\''] = "‘’‚‛ʼ´′「」『』",
            ['"'] = "“”„‟«»",
            ['-'] = "–—‐‑‒―−",
            ['~'] = "〜∼˜",
            [','] = "、",
            ['.'] = "。",
            [' '] = "\u00a0\u2002\u2003\u2009\u202f\u3000"
        }
        .SelectMany(shape => shape.Value.Select(other => (Other: other, Plain: shape.Key)))
        .ToDictionary(shape => shape.Other, shape => shape.Plain);

    private const char FirstFullWidth = '\uff01';
    private const char LastFullWidth = '\uff5e';
    private const int FullWidthOffset = 0xfee0;

    public static string Plain(string text)
    {
        return Ascii.IsValid(text)
            ? text
            : string.Create(text.Length, text, static (plain, from) =>
            {
                for (var i = 0; i < plain.Length; i++) plain[i] = Plain(from[i]);
            });
    }

    private static char Plain(char letter)
    {
        if (OtherShapes.TryGetValue(letter, out var plain)) return plain;
        return letter is >= FirstFullWidth and <= LastFullWidth ? (char)(letter - FullWidthOffset) : letter;
    }

    public static string Fold(string text)
    {
        if (Ascii.IsValid(text)) return OneSpace(text.ToLowerInvariant());

        var bare = new string(Readable(text).Normalize(NormalizationForm.FormKD)
            .Where(letter => letter is < '\u0300' or > '\u036f').ToArray());
        return OneSpace(Plain(bare.Normalize(NormalizationForm.FormC)).ToLowerInvariant());
    }

    public static string Same(string text)
    {
        return Fold(text).Trim();
    }

    public static string Squeeze(string text)
    {
        return new string(Fold(text).Where(letter => IsLetterOrNumber(letter) || letter == '+').ToArray());
    }

    public static bool IsLetterOrNumber(char letter)
    {
        return char.IsLetter(letter) || char.IsNumber(letter);
    }

    public static bool IsLetterAt(string text, int at)
    {
        return at >= 0 && at < text.Length && IsLetterOrNumber(text[at]);
    }

    public static string Slice(string text, int from, int to)
    {
        var end = Math.Min(to, text.Length);
        return from >= end ? "" : text[from..end];
    }

    public static string Quote(string text)
    {
        return $"'{text.Replace("'", "''")}'";
    }

    public static string Clock(decimal seconds)
    {
        var whole = (long)Math.Min(Math.Round(seconds), long.MaxValue / 2m);
        return string.Create(CultureInfo.InvariantCulture, $"{whole / 60}:{whole % 60:00}");
    }

    public static string Number(decimal number)
    {
        return number.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static string Readable(string text)
    {
        return Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(text));
    }

    private static string OneSpace(string text)
    {
        var spaced = new StringBuilder(text.Length);
        foreach (var letter in text)
            if (!char.IsWhiteSpace(letter)) spaced.Append(letter);
            else if (spaced.Length == 0 || spaced[^1] != ' ') spaced.Append(' ');
        return spaced.ToString();
    }
}
