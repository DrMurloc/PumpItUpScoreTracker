using System.Globalization;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed class SaidValue
{
    public const string Counted = "count";
    public const string DrawnBig = "drawn";
    public const string InOrder = "place";
    public const string Small = "few";

    private readonly bool _startsWithACapital;
    private readonly Func<RecapWords, string> _write;

    private SaidValue(string kind, Func<RecapWords, string> write, bool startsWithACapital = false)
    {
        Kind = kind;
        _write = write;
        _startsWithACapital = startsWithACapital;
    }

    public string Kind { get; }

    public string In(RecapWords words, bool opensASentence)
    {
        var written = _write(words);
        return opensASentence && _startsWithACapital ? words.WithACapital(written) : written;
    }

    public static SaidValue Few(int count)
    {
        return new SaidValue(count < RecapWords.WrittenOut.Count ? Small : Counted, words => words.Few(count), true);
    }

    public static SaidValue Drawn(int count)
    {
        return new SaidValue(DrawnBig, words => words.Count(count));
    }

    public static SaidValue Place(int place)
    {
        return new SaidValue(InOrder, words => words.Place(place));
    }

    public static SaidValue Percent(double share, int decimals = 0)
    {
        return new SaidValue("percent", words => words.Percent(share, decimals));
    }

    public static SaidValue MonthOf(DateOnly day)
    {
        return new SaidValue("month", words => words.Month(day), true);
    }

    public static SaidValue Weekday(string days)
    {
        return new SaidValue("weekday", _ => days, true);
    }

    public static SaidValue Duration(string time)
    {
        return new SaidValue("duration", _ => time);
    }

    public static SaidValue Level(ChartType type, int level)
    {
        return new SaidValue("level", _ => RecapWords.LevelOf(type, level));
    }

    public static SaidValue SongOf(Chart chart)
    {
        return new SaidValue("song", _ => RecapWords.LongWordsMayBreak(RecapWords.SongOf(chart)));
    }

    public static SaidValue Artist(string artist)
    {
        return new SaidValue("artist", _ => artist);
    }

    public static SaidValue Title(string title)
    {
        return new SaidValue("title", _ => RecapWords.Typeset(title));
    }

    public static implicit operator SaidValue(int count)
    {
        return new SaidValue(Counted, words => words.Count(count));
    }

    public static implicit operator SaidValue(double number)
    {
        return new SaidValue(Counted, words => words.OneDecimal(number));
    }

    public static implicit operator SaidValue(DateOnly day)
    {
        return new SaidValue("day", words => words.Day(day));
    }

    public static implicit operator SaidValue(Chart chart)
    {
        return new SaidValue("chart", _ => RecapWords.NameOf(chart));
    }

    public static implicit operator SaidValue(MixEnum mix)
    {
        return new SaidValue("mix", _ => RecapWords.Typeset(mix.GetName()));
    }

    public static implicit operator SaidValue(RecapPerson person)
    {
        return new SaidValue("person", _ => person.Name);
    }

    public static implicit operator SaidValue(PhoenixLetterGrade grade)
    {
        return new SaidValue("grade", _ => grade.GetName());
    }
}
