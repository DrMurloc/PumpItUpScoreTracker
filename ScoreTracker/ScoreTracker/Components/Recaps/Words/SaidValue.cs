using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed class SaidValue
{
    private readonly Func<RecapWords, string> _write;

    private SaidValue(string kind, Func<RecapWords, string> write)
    {
        Kind = kind;
        _write = write;
    }

    public string Kind { get; }

    public string In(RecapWords words)
    {
        return _write(words);
    }

    public static implicit operator SaidValue(int count)
    {
        return new SaidValue("count", words => words.Count(count));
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
}
