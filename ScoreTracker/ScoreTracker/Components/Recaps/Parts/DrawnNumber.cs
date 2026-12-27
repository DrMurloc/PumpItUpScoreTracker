using System.Text.RegularExpressions;
using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public sealed partial record DrawnNumber(IReadOnlyList<PlacedDigit> Digits, double Width)
{
    private const int Gap = 8;
    private const int Space = 20;
    private const int AtHalfTheHeight = 44;
    private const double SizeOfWordsBefore = .55;
    private const double SizeOfADot = .6;

    public (double From, IReadOnlyList<PlacedDigit> Digits)? Ending { get; private init; }

    public IReadOnlyList<WordsBesideANumber> Words { get; private init; } = Array.Empty<WordsBesideANumber>();

    public static DrawnNumber Of(string text)
    {
        var before = BeforeTheNumber().Match(text);
        var after = AfterTheNumber().Match(text);
        var words = new List<WordsBesideANumber>();
        var from = 0d;
        if (before.Success)
        {
            var sign = before.Groups[1].Value;
            words.Add(new WordsBesideANumber(0, 38, SizeOfWordsBefore, TitleFace.LettersOf(sign)));
            from = TitleFace.WidthOf(sign) * SizeOfWordsBefore + 10;
        }

        var (digits, end) = InARow(text[before.Length..^after.Length], from);
        if (!after.Success) return new DrawnNumber(digits, end - Gap) { Words = words };

        var (dot, ending) = (after.Groups[1].Value, after.Groups[2].Value);
        if (ending.All(letter => MachineDigits.Of(letter) != null))
        {
            var (letters, width) = InARow(ending, 0);
            return new DrawnNumber(digits, end + 2 + (width - Gap) / 2) { Ending = (end + 2, letters), Words = words };
        }

        if (dot.Length > 0)
            words.Add(new WordsBesideANumber(end - 2, MachineDigits.Height * (1 - SizeOfADot), SizeOfADot,
                Array.Empty<TitleLetter>()) { Dot = MachineDigits.Of('.') });

        var (foot, size) = PlaceOf(ending);
        words.Add(new WordsBesideANumber(end + 2, foot, size, TitleFace.LettersOf(ending)));
        return new DrawnNumber(digits, end + 2 + TitleFace.WidthOf(ending) * size) { Words = words };
    }

    private static (double Foot, double Size) PlaceOf(string ending)
    {
        if (!TitleFace.IsInSquareLetters(ending)) return (AtHalfTheHeight, .64);

        return SaysWhichPlace().IsMatch(ending) ? (AtHalfTheHeight, .52) : (MachineDigits.Height - 3, .56);
    }

    private static (IReadOnlyList<PlacedDigit> Digits, double End) InARow(string text, double from)
    {
        var digits = new List<PlacedDigit>();
        foreach (var letter in text)
        {
            if (MachineDigits.Of(letter) is not { } digit)
            {
                from += Space;
                continue;
            }

            digits.Add(new PlacedDigit(digit, from));
            from += digit.Width + Gap;
        }

        return (digits, from);
    }

    [GeneratedRegex(@"^([^\d.,%\s]+)\s*(?=\d)", RegexOptions.None, 10_000)]
    private static partial Regex BeforeTheNumber();

    [GeneratedRegex(@"(\.?)([^\d.,%?\s]+)$", RegexOptions.None, 10_000)]
    private static partial Regex AfterTheNumber();

    [GeneratedRegex("^[위位]", RegexOptions.None, 10_000)]
    private static partial Regex SaysWhichPlace();
}

public sealed record PlacedDigit(MachineDigit Digit, double X);

public sealed record WordsBesideANumber(double X, double Foot, double Size, IReadOnlyList<TitleLetter> Letters)
{
    public MachineDigit? Dot { get; init; }
}
