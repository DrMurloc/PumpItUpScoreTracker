using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Storybook;

public sealed record SampleFilters
{
    public const string Type = "type";
    public const string Level = "level";
    public const string Top = "top";
    public const string Grade = "grade";
    public const string Length = "length";
    public const string Artist = "artist";
    public const string Plate = "plate";

    public const string Singles = "Singles";
    public const string Doubles = "Doubles";
    public const string InTheTop = "In it";
    public const string Short = "Under 2:00";
    public const string Middling = "2:00 to 2:30";
    public const string Long = "Over 2:30";

    private const int Named = 2;
    private const int TwoMinutes = 120;
    private const int TwoAndAHalf = 150;

    public static readonly NumberSpan EveryLevel = new(20, 26);

    private static readonly SampleScore[] Charts = SampleScores.All.Where(score => score.Worth != null).OrderByDescending(score => score.Worth).ToArray();

    private static readonly IReadOnlyList<(string Field, string Words, Func<SampleScore, string> Of)> Sets =
    [
        (Type, "", score => score.Chart.Type == ChartType.Single ? Singles : Doubles), (Top, "", score => score.Rank == null ? "Not in it" : InTheTop),
        (Grade, "Grade", score => PhoenixScore.From(score.Number!.Value).LetterGradeFor(MixEnum.Phoenix2).GetName()), (Length, "Length", score => LengthOf(score)),
        (Artist, "Artist", score => $"{score.Chart.Song.Artist}"), (Plate, "Plate", score => PhoenixPlateHelperMethods.ParseShorthand(score.Plate!).GetName())
    ];

    private static readonly IReadOnlyDictionary<string, string[]> Answers = new Dictionary<string, string[]>
    {
        [Type] = [Singles, Doubles], [Top] = [InTheTop, "Not in it"], [Length] = [Short, Middling, Long],
        [Grade] = Enum.GetValues<PhoenixLetterGrade>().OrderDescending().Select(grade => grade.GetName()).Where(grade => IsThere(Grade, grade)).ToArray(),
        [Plate] = Enum.GetValues<PhoenixPlate>().OrderDescending().Select(plate => plate.GetName()).ToArray(),
        [Artist] = Charts.GroupBy(score => $"{score.Chart.Song.Artist}").Where(artist => artist.Count() > 1).OrderByDescending(artist => artist.Count()).ThenBy(artist => artist.Key, StringComparer.OrdinalIgnoreCase).Select(artist => artist.Key).ToArray()
    };

    public NumberSpan Levels { get; init; } = EveryLevel;

    private IReadOnlyDictionary<string, IReadOnlySet<string>> Picked { get; init; } = new Dictionary<string, IReadOnlySet<string>>();

    public SampleScore[] Found => FoundBut(null);

    public string Letter => In(Type) is { Count: 1 } types ? types.Single()[..1] : "";

    public IReadOnlySet<string> In(string field) => Picked.GetValueOrDefault(field) ?? new HashSet<string>();

    public SampleFilters With(string field, params IEnumerable<string> picked) => this with { Picked = new Dictionary<string, IReadOnlySet<string>>(Picked) { [field] = picked.ToHashSet() } };

    public SampleFilters Without(string field) => field is Level or Type ? With(Type) with { Levels = EveryLevel } : With(field);

    public Choice<string>[] AnswersTo(string field)
    {
        var rest = FoundBut(field);
        return Answers[field].Select(answer => new Choice<string>(answer, answer) { Count = rest.Count(score => OfSet(field)(score) == answer) }).ToArray();
    }

    public int[] AtEachLevel()
    {
        var rest = FoundBut(Level);
        return Enumerable.Range((int)EveryLevel.From!, (int)(EveryLevel.To - EveryLevel.From) + 1).Select(level => rest.Count(score => score.Chart.Level == level)).ToArray();
    }

    public IEnumerable<AppliedFilter> Applied()
    {
        var (from, to) = ((int)Levels.From!, (int)Levels.To);
        if (Levels != EveryLevel) yield return On(Level, "Level", from == to ? $"{Letter}{to}" : $"{Letter}{from} to {Letter}{to}");
        else if (Letter.Length > 0) yield return On(Type, In(Type).Single());
        if (In(Top) is { Count: 1 } top) yield return On(Top, top.Contains(InTheTop) ? "In your top 50" : "Not in your top 50");
        foreach (var (field, words, _) in Sets.Where(set => set.Words.Length > 0 && In(set.Field).Count > 0)) yield return On(field, words, InWords(Answers[field].Where(In(field).Contains).Select(answer => field == Length ? answer.ToLowerInvariant() : answer).ToArray()));
    }

    public static string Counted(int charts) => charts == 1 ? "1 chart" : $"{charts} charts";

    private AppliedFilter On(string field, string words, string? value = null) => new(words) { Field = field, Value = value, Without = Found.Length > 0 ? 0 : Without(field).Found.Length };

    private SampleScore[] FoundBut(string? field) => Charts.Where(score => (field == Level || (score.Chart.Level >= Levels.From && score.Chart.Level <= Levels.To))
        && Picked.All(set => set.Key == field || set.Value.Count == 0 || set.Value.Contains(OfSet(set.Key)(score)))).ToArray();

    private static Func<SampleScore, string> OfSet(string field) => Sets.Single(set => set.Field == field).Of;

    private static bool IsThere(string field, string answer) => Charts.Any(score => OfSet(field)(score) == answer);

    private static string LengthOf(SampleScore score) => score.Chart.Song.Duration.TotalSeconds switch { < TwoMinutes => Short, <= TwoAndAHalf => Middling, _ => Long };

    private static string InWords(string[] picked) => picked.Length <= Named ? string.Join(" and ", picked) : $"{string.Join(", ", picked[..Named])} and {picked.Length - Named} more";
}
