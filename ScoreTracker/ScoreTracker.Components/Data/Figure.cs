using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal static class Figure
{
    public const string Dash = "–";

    private const string Signs = "+-−";
    private const int Cents = 3;
    private const int Thousand = 3;

    public static bool IsNone(string? number) => string.IsNullOrWhiteSpace(number) || number.Trim() is Dash or "-" or "—";

    public static string Shown(string? number) => IsNone(number) ? Dash : number!.Trim();

    public static RenderFragment WithQuietCents(string? number) => builder =>
    {
        var (whole, cents) = Split(Shown(number));
        builder.AddContent(0, whole);
        if (cents.Length > 0) builder.AddMarkupContent(1, $"<i>{cents}</i>");
    };

    public static (string Whole, string Cents) Split(string number)
    {
        var at = number.Length - Cents;
        return at > 0 && number[at] is '.' or ',' && number[(at + 1)..].All(char.IsAsciiDigit) && IsWhole(number[..at])
            ? (number[..at], number[at..])
            : (number, "");
    }

    public static int? CountOf(string? number)
    {
        if (IsNone(number)) return null;
        var groups = Split(Shown(number)).Whole.Split('.', ',', ' ', '\u00a0', '\u202f');
        return groups.All(group => group.All(char.IsAsciiDigit)) && groups.Skip(1).All(group => group.Length == Thousand)
            && int.TryParse(string.Concat(groups), NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            ? count
            : null;
    }

    public static double WidthOf(string? number) => Math.Round(Shown(number).Sum(letter => letter switch
    {
        '.' or ',' or ':' or '\'' => .23,
        '#' or '%' => .7,
        _ => char.IsWhiteSpace(letter) ? .23 : .5
    }), 2);

    public static double LeanOf(string? number) => Shown(number)[0] switch
    {
        '1' => .065,
        '4' => .02,
        '5' => .055,
        '6' or '8' => .05,
        '9' => .04,
        '#' => .035,
        '–' or '+' => .025,
        _ => .045
    };

    private static bool IsWhole(string number)
    {
        var digits = Signs.Contains(number[0]) ? number[1..] : number;
        return digits.Length > 0 && char.IsAsciiDigit(digits[0])
            && digits.All(letter => char.IsAsciiDigit(letter) || letter is '.' or ',' || char.IsWhiteSpace(letter));
    }
}
