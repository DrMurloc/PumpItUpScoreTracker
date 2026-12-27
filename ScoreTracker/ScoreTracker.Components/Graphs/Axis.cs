using System.Globalization;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

[Says("What stands along one side of a graph.")]
public sealed record Axis(
    [property: Says("Its first number. Without one, bars begin at zero, and a line at the round number under its lowest.")] double? From = null,
    [property: Says("Its last number. An X axis has a step for each whole number between the two.")] double? To = null)
{
    private const string LongMonth = "MMMM";
    private const string Month = "MMM";
    private const string InEnglish = "d MMM";
    private const double Close = 1e-6;

    [Says("The steps of an X axis as days. They’re written in the reader’s language, and the table has the newest first.")]
    public IReadOnlyList<DateOnly> Days { get; init; } = [];

    [Says("The steps of an X axis as words: grades, seasons.")]
    public IReadOnlyList<string> Words { get; init; } = [];

    [Says("What it is, the head over it in the table: “Week”, “Charts”.")]
    public string? Name { get; init; }

    [Says("What a step of the X axis is called when it’s read by itself: “Level {0}”.")]
    public string? Read { get; init; }

    [Says("How a number is written: `Written.Place`, or a function of your own. Without one it’s `Written.Number`.")]
    public Func<double, string>? Write { get; init; }

    [Says("The numbers that stand along it: `[0, 50, 100]`, or with words of their own: `new(1800, “0:30”)`. Without any they’re round ones.")]
    public IReadOnlyList<GraphMark> Marks { get; init; } = [];

    [Says("Puts the lowest at the top, for places.")]
    public bool Flip { get; init; }

    internal bool IsTime => Days.Count > 0;

    internal bool HasCents => Write == Written.Cents;

    internal int Steps => IsTime ? Days.Count : Words.Count > 0 ? Words.Count : From is { } from && To is { } to ? (int)Math.Round(to - from) + 1 : 0;

    internal string HeadIn(IStringLocalizer l) => Name ?? (IsTime ? l["Date"] : "");

    internal string Say(double number) => (Write ?? Written.Number)(number);

    internal string At(int step) => IsTime ? step < Days.Count ? DayOf(Days[step]) : ""
        : Words.Count > 0 ? step < Words.Count ? Words[step] : ""
        : From is { } from ? Say(from + step)
        : "";

    internal string ReadAt(int step) => At(step) is { Length: > 0 } words && Read != null ? Read.Replace("{0}", words) : At(step);

    internal bool IsMarked(int step) => Marks.Count == 0 || (From is { } from && Marks.Any(mark => Math.Abs(from + step - mark.At) < Close));

    internal double StepOf(double number) => From is { } from && !IsTime ? number - from : number;

    private static string DayOf(DateOnly day)
    {
        var reader = CultureInfo.CurrentUICulture;
        return reader.TwoLetterISOLanguageName == "en" ? day.ToString(InEnglish, CultureInfo.InvariantCulture) : day.ToString(reader.DateTimeFormat.MonthDayPattern.Replace(LongMonth, Month), reader);
    }
}
