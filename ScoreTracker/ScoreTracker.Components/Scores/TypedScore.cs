using System.Globalization;
using System.Text;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Components;

internal sealed record TypedScore(string Digits, bool IsExact)
{
    public static readonly TypedScore Nothing = new("", false);

    private const string StartOfTheHighest = "1000";
    private const int Usually = 6;
    private const int Most = 7;
    private const int Together = 3;
    private const int Zeros = 1000;
    private const int LeastWorthZeros = 100;

    public static int Highest => PhoenixScore.Max;

    public static string Comma => NumberFormatInfo.CurrentInfo.NumberGroupSeparator;

    public int Number => Digits.Length == 0 ? 0 : int.Parse(Digits, CultureInfo.InvariantCulture);

    public bool IsWhole => Digits.Length > 0 && (IsExact || Digits.Length >= Places);

    public int Left => IsWhole ? 0 : Places - Digits.Length;

    public int? Offer => !IsWhole && (Digits.Length == Together || Digits == StartOfTheHighest) && Number >= LeastWorthZeros ? Number * Zeros : null;

    public bool IsTooHigh => IsWhole && Number > Highest;

    public int? Value => IsWhole && !IsTooHigh ? Number : null;

    public int? Nearest => IsTooHigh ? null
        : IsWhole ? Number
        : Digits.Length < Together ? null
        : IsAtTheTop ? Highest
        : int.Parse(Digits[..Together], CultureInfo.InvariantCulture) * Zeros;

    public string Text => IsExact ? Number.ToString("N0") : string.Join(Comma, Groups);

    private int FirstGroup => Digits.Length > Usually || IsAtTheTop ? 1 : Together;

    private bool IsAtTheTop => Digits.StartsWith(StartOfTheHighest, StringComparison.Ordinal);

    private int Places => IsAtTheTop ? Most : Usually;

    private IEnumerable<string> Groups => Digits.Length <= FirstGroup ? [Digits] : [Digits[..FirstGroup], .. Digits[FirstGroup..].Chunk(Together).Select(group => new string(group))];

    public bool IsBeforeAComma(int place) => place == FirstGroup || place == FirstGroup + Together;

    public static TypedScore Of(string? text, string? meant = null)
    {
        var digits = string.Concat((text ?? "").Normalize(NormalizationForm.FormKC).Where(char.IsAsciiDigit).Take(Most));
        return new TypedScore(digits, digits.Length > 0 && digits == meant);
    }

    public static TypedScore Exactly(string text) => Of(text) is { Digits.Length: > 0 } typed ? typed with { IsExact = true } : Nothing;

    public static TypedScore Of(int? number) => number is { } given ? new TypedScore(given.ToString(CultureInfo.InvariantCulture), true) : Nothing;
}
