namespace ScoreTracker.Storybook;

public sealed record SamplePeers(string Name, string Note, string InASentence, IReadOnlyList<int> Singles, IReadOnlyList<int> Doubles)
{
    public static readonly IReadOnlyList<SamplePeers> Groups =
    [
        Of("Rivals", "4 players, 1 only on the official boards", "Rivals", (5, 5), (40, 40), (70, 71)),
        new("Competitive level", "71 in Singles, 58 in Doubles", "your competitive level", People((10, 54), (80, 105)), People((20, 53), (90, 113))),
        new("PUMBILITY peers", "104 in Singles, 96 in Doubles", "your PUMBILITY peers", People((30, 60), (80, 152)), People((30, 60), (90, 154))),
        Of("Bay Area Pump", "42 members", "Bay Area Pump", (14, 51), (65, 68)), Of("NorCal Pump", "31 members", "NorCal Pump", (0, 27), (62, 64)),
        Of("United States", "62 players", "United States", (0, 61)), Of("World", "3,017 players", "World", (0, 3016))
    ];

    public static string InWords(IReadOnlyCollection<SamplePeers> picked)
    {
        var names = picked.Select(group => group.InASentence).ToArray();
        var words = names.Length switch { 0 => "nobody, so your scores have no color", > 2 => $"{names[0]}, {names[1]} and {names.Length - 2} more", _ => string.Join(" and ", names) };
        return $"{char.ToUpperInvariant(words[0])}{words[1..]}";
    }

    public static string Counted(IReadOnlyCollection<SamplePeers> picked) => picked.Count == 0 ? "None ticked, so your scores have no color."
        : $"Right now: {picked.SelectMany(group => group.Singles).Distinct().Count():N0} players in Singles, {picked.SelectMany(group => group.Doubles).Distinct().Count():N0} in Doubles.";

    private static SamplePeers Of(string name, string note, string inASentence, params (int From, int To)[] people) => new(name, note, inASentence, People(people), People(people));

    private static int[] People(params (int From, int To)[] spans) => spans.SelectMany(span => Enumerable.Range(span.From, span.To - span.From + 1)).ToArray();
}
