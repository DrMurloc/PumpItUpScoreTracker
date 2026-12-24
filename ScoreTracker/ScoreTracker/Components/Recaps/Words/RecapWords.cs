using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Localization;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed partial class RecapWords(CultureInfo language, int year)
{
    public const char LineMayEnd = '\u200b';
    public const char WordMayBreak = '\u00ad';
    private const char StaysTogether = '\u2060';
    private const char SpaceThatHolds = '\u00a0';
    private const string Star = "*";
    private const int GivesUpAfter = 1_000;

    public static readonly IReadOnlyList<string> WrittenOut = new[]
        { "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" };

    public bool NamesGoWithoutTheTitleFace => IsJapanese || language.TwoLetterISOLanguageName == "ko";

    public string BetweenSentences => IsJapanese ? string.Empty : " ";

    public bool IsEnglish => language.Name == "en-US";

    private bool IsJapanese => language.TwoLetterISOLanguageName == "ja";

    public Said Say(string text, params IReadOnlyList<SaidValue> values)
    {
        var stretches = new List<SaidStretch> { new(false, new List<SaidPiece>()) };
        var parts = PlaceOrStar().Split(text.Replace(WordMayBreak.ToString(), string.Empty));
        var written = Written(parts, values);
        var opensASentence = true;
        SaidPiece? value = null;
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0) continue;

            if (parts[i] == Star)
            {
                stretches.Add(new SaidStretch(!stretches[^1].IsGold, new List<SaidPiece>()));
            }
            else if (written.TryGetValue(i, out var write))
            {
                value = write(opensASentence);
                stretches[^1].Pieces.Add(value);
                opensASentence = false;
            }
            else
            {
                stretches[^1].Pieces.Add(new SaidPiece(Following(value, parts[i])));
                value = null;
                if (!OnlyOpens().IsMatch(parts[i])) opensASentence = EndOfASentence().IsMatch(parts[i].TrimEnd());
            }
        }

        return new Said(stretches, text.Contains(LineMayEnd));
    }

    public string Plain(string text, params IReadOnlyList<SaidValue> values)
    {
        return WithoutMarks(Say(text, values).ToString());
    }

    public string Count(int count)
    {
        return count.ToString("N0", language);
    }

    public string Few(int count)
    {
        return IsEnglish && count < WrittenOut.Count ? WrittenOut[count] : Count(count);
    }

    public string OneDecimal(double number)
    {
        return number.ToString("N1", language);
    }

    public string Percent(double share, int decimals)
    {
        return share.ToString($"P{decimals}", language).Replace(' ', SpaceThatHolds);
    }

    public string Place(int place)
    {
        return IsEnglish ? Count(place) + PlaceText.OrdinalSuffix(place) : Count(place);
    }

    public string Month(DateOnly day)
    {
        return day.ToString("MMMM", language);
    }

    public string Time(Said time)
    {
        var written = time.ToString().Replace(StaysTogether.ToString(), string.Empty);
        return IsEnglish ? written : NumberBeforeItsUnit().Replace(written, $"$1{SpaceThatHolds}");
    }

    public string WithACapital(string words)
    {
        return words.Length > 0 && char.IsLower(words[0]) ? char.ToUpper(words[0], language) + words[1..] : words;
    }

    public string Day(DateOnly day)
    {
        if (IsEnglish) return day.ToString(day.Year < year ? "MMMM d, yyyy" : "MMMM d", language);

        var written = day.Year < year ? LongDate.Of(day) : day.ToString("M", language);
        return language.TwoLetterISOLanguageName switch
        {
            "ko" => written.Replace(' ', SpaceThatHolds),
            "fr" => WithItsMonth(FirstAs("1er", written)),
            "pt" => WithItsMonth(FirstAs("1º", written)),
            _ => WithItsMonth(written)
        };
    }

    public static string NameOf(Chart chart)
    {
        return LongWordsMayBreak(Typeset($"{SongOf(chart)} {LevelOf(chart)}"));
    }

    public static string SongOf(Chart chart)
    {
        return Typeset(((string)chart.Song.Name).Replace(" - SHORT CUT -", " Short Cut")
            .Replace(" - FULL SONG -", " Full Song"));
    }

    public static string LevelOf(Chart chart)
    {
        return chart.Type == ChartType.CoOp ? $"Co-op ×{chart.PlayerCount}" : chart.DifficultyString;
    }

    public static string LevelOf(ChartType type, int level)
    {
        return $"{type.GetShortHand()}{level}";
    }

    public static string LongWordsMayBreak(string name)
    {
        return name.Replace("Pneumonoultramicroscopicsilicovolcanoconiosis",
            "Pneumono\u00adultra\u00admicroscopic\u00adsilico\u00advolcano\u00adconiosis");
    }

    public static string Typeset(string text)
    {
        var typeset = text.Replace('\'', '’');
        typeset = MixAndItsNumber().Replace(typeset, $"$1{SpaceThatHolds}2");
        typeset = CoOpAndItsNumber().Replace(typeset, $"Co-op{SpaceThatHolds}×$1");
        typeset = CoOp().Replace(typeset, $"$1-{StaysTogether}$2");
        return SpaceBesideAMark().Replace(typeset, SpaceThatHolds.ToString());
    }

    public static string WithoutMarks(string text)
    {
        return string.Concat(text.Where(letter => letter is not (LineMayEnd or WordMayBreak or StaysTogether)));
    }

    private Dictionary<int, Func<bool, SaidPiece>> Written(string[] parts, IReadOnlyList<SaidValue> values)
    {
        var written = new Dictionary<int, Func<bool, SaidPiece>>();
        for (var i = 1; i < parts.Length; i += 2)
        {
            if (parts[i][0] != '{') continue;

            var at = int.Parse(parts[i][1..^1], CultureInfo.InvariantCulture);
            var value = values[at];
            var (sign, counter) = value.Kind switch
            {
                SaidValue.InOrder => (TakenFrom(parts, i - 1, SignOfANumber()), TakenFrom(parts, i + 1, CounterOfANumber())),
                SaidValue.DrawnBig => (string.Empty, TakenFrom(parts, i + 1, CounterOfANumber())),
                _ => (string.Empty, string.Empty)
            };
            var kind = value.Kind == SaidValue.Small && !IsEnglish ? SaidValue.Counted : value.Kind;
            written[i] = opensASentence => value.Kind == SaidValue.DrawnBig
                ? new SaidPiece(value.In(this, opensASentence), at, kind) { Counter = counter }
                : new SaidPiece(sign + value.In(this, opensASentence) + counter, at, kind);
        }

        return written;
    }

    private string TakenFrom(string[] parts, int part, Regex whatBelongsToTheNumber)
    {
        if (IsEnglish) return string.Empty;

        var taken = whatBelongsToTheNumber.Match(parts[part]).Value;
        if (taken.Length > 0) parts[part] = whatBelongsToTheNumber.Replace(parts[part], string.Empty);
        return taken;
    }

    private string Following(SaidPiece? value, string text)
    {
        var typeset = Typeset(text);
        if (value == null) return typeset;

        if (typeset[0] is '.' or '。' && EndOfASentence().IsMatch(value.Text)) typeset = typeset[1..];
        return IsJapanese && typeset is [>= '\u3040' and <= '\u9fff', ..] ? StaysTogether + typeset : typeset;
    }

    private static string FirstAs(string first, string day)
    {
        return day.StartsWith("1 ", StringComparison.Ordinal) ? first + day[1..] : day;
    }

    private static string WithItsMonth(string day)
    {
        return DayBeforeItsMonth().Replace(day,
            m => m.Groups[1].Value + SpaceThatHolds + (m.Groups[2].Success ? $"de{SpaceThatHolds}" : string.Empty));
    }

    [GeneratedRegex(@"(\{\d+\}|\*)", RegexOptions.None, GivesUpAfter)]
    private static partial Regex PlaceOrStar();

    [GeneratedRegex(@"(Ph\p{L}+) 2(?!\d)", RegexOptions.None, GivesUpAfter)]
    private static partial Regex MixAndItsNumber();

    [GeneratedRegex(@"Co-op ×(\d)", RegexOptions.None, GivesUpAfter)]
    private static partial Regex CoOpAndItsNumber();

    [GeneratedRegex(@"\b(co)-(op)", RegexOptions.IgnoreCase | RegexOptions.ECMAScript, GivesUpAfter)]
    private static partial Regex CoOp();

    [GeneratedRegex("(?<=«) | (?=[?!:»])", RegexOptions.None, GivesUpAfter)]
    private static partial Regex SpaceBesideAMark();

    [GeneratedRegex("[.!?。！？][\"”’)」』]*$", RegexOptions.None, GivesUpAfter)]
    private static partial Regex EndOfASentence();

    [GeneratedRegex("^[\\s¿¡\"“«„(「『]+$", RegexOptions.None, GivesUpAfter)]
    private static partial Regex OnlyOpens();

    [GeneratedRegex(@"^(?:[^\s\u200b、。]{1,5}(?=\u200b)|位|[\uac00-\ud7afa-zªº°]+)", RegexOptions.None, GivesUpAfter)]
    private static partial Regex CounterOfANumber();

    [GeneratedRegex(@"(?:n\.?\s?[º°]|n\.|no\.|#)[\s\u00a0]*$", RegexOptions.IgnoreCase, GivesUpAfter)]
    private static partial Regex SignOfANumber();

    [GeneratedRegex(@"(\d) (?=h\b|min)", RegexOptions.None, GivesUpAfter)]
    private static partial Regex NumberBeforeItsUnit();

    [GeneratedRegex(@"^(\S+) (?:(de) )?", RegexOptions.None, GivesUpAfter)]
    private static partial Regex DayBeforeItsMonth();
}
