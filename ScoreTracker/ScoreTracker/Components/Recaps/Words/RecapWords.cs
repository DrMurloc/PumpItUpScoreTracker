using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Localization;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed class RecapWords(CultureInfo language, int year)
{
    public const char LineMayEnd = '\u200b';
    private const char WordMayBreak = '\u00ad';
    private const char StaysTogether = '\u2060';
    private const char SpaceThatHolds = '\u00a0';
    private const string Star = "*";

    private static readonly Regex PlaceOrStar = new(@"(\{\d+\}|\*)", RegexOptions.Compiled);
    private static readonly Regex MixAndItsNumber = new(@"(Ph\p{L}+) 2(?!\d)", RegexOptions.Compiled);
    private static readonly Regex CoOpAndItsNumber = new(@"Co-op ×(\d)", RegexOptions.Compiled);
    private static readonly Regex CoOp = new(@"\b(co)-(op)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex SpaceBesideAMark = new("(?<=«) | (?=[?!:»])", RegexOptions.Compiled);
    private static readonly Regex EndOfASentence = new("[.!?。！？][\"”’)」』]*$", RegexOptions.Compiled);
    private static readonly Regex JapaneseLetterFirst = new("^[\u3040-\u9fff]", RegexOptions.Compiled);
    private static readonly Regex DayBeforeItsMonth = new(@"^(\S+) (?:(de) )?", RegexOptions.Compiled);
    private static readonly Regex FirstOfTheMonth = new("^1(?= )", RegexOptions.Compiled);
    private static readonly Regex Marks = new("[\u200b\u00ad\u2060]", RegexOptions.Compiled);

    public bool NamesGoWithoutTheTitleFace => IsJapanese || language.TwoLetterISOLanguageName == "ko";

    public string BetweenSentences => IsJapanese ? string.Empty : " ";

    private bool IsEnglish => language.Name == "en-US";

    private bool IsJapanese => language.TwoLetterISOLanguageName == "ja";

    public Said Say(string text, params IReadOnlyList<SaidValue> values)
    {
        var stretches = new List<SaidStretch> { new(false, new List<SaidPiece>()) };
        SaidPiece? value = null;
        foreach (var part in PlaceOrStar.Split(text.Replace(WordMayBreak.ToString(), string.Empty)).Where(p => p.Length > 0))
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
            "fr" => WithItsMonth(FirstOfTheMonth.Replace(written, "1er")),
            "pt" => WithItsMonth(FirstOfTheMonth.Replace(written, "1º")),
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
        typeset = MixAndItsNumber.Replace(typeset, $"$1{SpaceThatHolds}2");
        typeset = CoOpAndItsNumber.Replace(typeset, $"Co-op{SpaceThatHolds}×$1");
        typeset = CoOp.Replace(typeset, $"$1-{StaysTogether}$2");
        return SpaceBesideAMark.Replace(typeset, SpaceThatHolds.ToString());
    }

    public static string WithoutMarks(string text)
    {
        return Marks.Replace(text, string.Empty);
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

        if (typeset[0] is '.' or '。' && EndOfASentence.IsMatch(value.Text)) typeset = typeset[1..];
        return IsJapanese && JapaneseLetterFirst.IsMatch(typeset) ? StaysTogether + typeset : typeset;
    }

    private static string WithItsMonth(string day)
    {
        return DayBeforeItsMonth.Replace(day,
            m => m.Groups[1].Value + SpaceThatHolds + (m.Groups[2].Success ? $"de{SpaceThatHolds}" : string.Empty));
    }
}
