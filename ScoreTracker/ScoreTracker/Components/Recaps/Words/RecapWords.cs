using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Localization;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed partial class RecapWords(CultureInfo language, int year)
{
    public const char LineMayEnd = '\u200b';
    private const char WordMayBreak = '\u00ad';
    private const char StaysTogether = '\u2060';
    private const char SpaceThatHolds = '\u00a0';
    private const string Star = "*";
    private const int GivesUpAfter = 1_000;

    public bool NamesGoWithoutTheTitleFace => IsJapanese || language.TwoLetterISOLanguageName == "ko";

    public string BetweenSentences => IsJapanese ? string.Empty : " ";

    private bool IsEnglish => language.Name == "en-US";

    private bool IsJapanese => language.TwoLetterISOLanguageName == "ja";

    public Said Say(string text, params IReadOnlyList<SaidValue> values)
    {
        var stretches = new List<SaidStretch> { new(false, new List<SaidPiece>()) };
        SaidPiece? value = null;
        foreach (var part in PlaceOrStar().Split(text.Replace(WordMayBreak.ToString(), string.Empty)).Where(p => p.Length > 0))
        {
            if (part == Star)
            {
                stretches.Add(new SaidStretch(!stretches[^1].IsGold, new List<SaidPiece>()));
                continue;
            }

            var piece = part[0] == '{' ? Valued(part, values) : new SaidPiece(Following(value, part));
            stretches[^1].Pieces.Add(piece);
            value = piece.Kind == null ? null : piece;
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

    private SaidPiece Valued(string place, IReadOnlyList<SaidValue> values)
    {
        var at = int.Parse(place[1..^1], CultureInfo.InvariantCulture);
        return new SaidPiece(values[at].In(this), at, values[at].Kind);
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

    [GeneratedRegex(@"\b(co)-(op)", RegexOptions.IgnoreCase, GivesUpAfter)]
    private static partial Regex CoOp();

    [GeneratedRegex("(?<=«) | (?=[?!:»])", RegexOptions.None, GivesUpAfter)]
    private static partial Regex SpaceBesideAMark();

    [GeneratedRegex("[.!?。！？][\"”’)」』]*$", RegexOptions.None, GivesUpAfter)]
    private static partial Regex EndOfASentence();

    [GeneratedRegex(@"^(\S+) (?:(de) )?", RegexOptions.None, GivesUpAfter)]
    private static partial Regex DayBeforeItsMonth();
}
