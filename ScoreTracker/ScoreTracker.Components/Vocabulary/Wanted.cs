using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

internal sealed class Wanted
{
    private const int MostLetters = 100;

    private readonly string[] _words;
    private readonly string _whole;
    private readonly (Wanted Name, string Level)[] _endingInALevel;

    public Wanted(string typed)
    {
        Text = string.Concat(typed.Trim().EnumerateRunes().Take(MostLetters)).TrimEnd();
        _words = Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(word => Letterwise.Of(word).Letters).Where(letters => letters.Length > 0).ToArray();
        _whole = string.Concat(_words);
        _endingInALevel = _words.Select((_, at) => (new Wanted(_words[..at]), string.Concat(_words[at..]))).ToArray();
    }

    private Wanted(string[] words) => (Text, _words, _whole, _endingInALevel) = ("", words, string.Concat(words), []);

    public string Text { get; }

    public Closeness In<T>(Found<T> found)
    {
        var how = In(found.Name);
        if (found.Also != null) how = Closer(how, In(found.Also));
        if (found.Item is not Chart chart) return how;
        foreach (var (name, level) in _endingInALevel)
            if (IsTheLevelOf(chart, level, isAlone: name._words.Length == 0))
                how = Closer(how, name._words.Length == 0 ? Closeness.StartsTheName : name.In(found.Name));
        return how;
    }

    public IEnumerable<(int From, int To)> LettersIn(string name)
    {
        var letters = Letterwise.Of(name);
        var wanted = _endingInALevel.Select(each => each.Name).Append(this).LastOrDefault(each => each.In(name) != Closeness.Not);
        if (wanted == null) return [];
        return (letters.Hold(wanted._whole) == Closeness.Not ? wanted._words : [wanted._whole]).Select(letters.PlaceOf).OfType<(int, int)>();
    }

    private Closeness In(string name)
    {
        var letters = Letterwise.Of(name);
        var how = letters.Hold(_whole);
        return how == Closeness.Not && _words.Length > 1 && _words.All(word => letters.Hold(word) <= Closeness.StartsAWord) ? Closeness.InAnyOrder : how;
    }

    private static Closeness Closer(Closeness one, Closeness other) => one < other ? one : other;

    private static bool IsTheLevelOf(Chart chart, string typed, bool isAlone) => KindsOf(chart).Any(kind =>
        typed.StartsWith(kind, StringComparison.Ordinal) && $"{kind}{(chart.Type == ChartType.CoOp ? chart.PlayerCount : chart.Level)}".StartsWith(typed, StringComparison.Ordinal) && (typed.Length > kind.Length || !isAlone));

    private static IEnumerable<string> KindsOf(Chart chart)
    {
        yield return chart.Type switch
        {
            ChartType.CoOp => "c",
            ChartType.Double or ChartType.HalfDouble or ChartType.DoublePerformance => "d",
            _ => "s"
        };
        yield return chart.Type.GetShortHand().ToLowerInvariant();
        if (chart.Slot is { } slot) yield return Letterwise.Of(slot.GetName()).Letters;
    }
}
