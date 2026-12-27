using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public static class SampleBars
{
    private const string Singles = "chart-singles";
    private const string Doubles = "chart-doubles";
    private const string Quiet = "graph-quiet";

    private static readonly (string Scores, string Color)[] Buckets = [("990,000 and up", "grade-sssplus"), ("970,000", "grade-s"), ("950,000", "grade-aaa"), ("900,000", "grade-aa"), ("Under 900,000", Quiet)];

    private static readonly int[] YourNight =
    [
        0, 102, 161, 292, 351, 464, 490, 604, 655, 794, 826, 943, 963, 1093, 1121, 1260, 1324, 1466, 1507, 1619, 1658, 1790, 1833, 1979, 2216, 2321, 2368, 2501, 2543, 2651, 2698, 2828, 2860, 2969, 3004, 3152,
        3173, 3280, 3307, 3445, 3473, 3578, 3600, 3748, 3811, 3928, 3965, 4094, 4420, 4537, 4557, 4694, 4720, 4830, 4893, 4995, 5031, 5149, 5177, 5282, 5327, 5456, 5520, 5665, 5695, 5805, 5828, 5959, 5991, 6129, 6174, 6300
    ];

    private static readonly int[] TheirNight =
    [
        0, 117, 156, 302, 326, 462, 495, 658, 676, 810, 840, 985, 1030, 1185, 1216, 1360, 1402, 1568, 1595, 1715, 1766, 1917, 1958, 2105, 2140, 2257, 2303, 2437, 2453, 2580, 2596, 2748, 2805, 2953, 2983, 3145,
        3196, 3352, 3379, 3512, 3729, 3876, 3933, 4052, 4072, 4190, 4217, 4352, 4383, 4503, 4546, 4674, 4709, 4829, 4864, 4993, 5022, 5148, 5181, 5326, 5372, 5527, 5567, 5726, 5779, 5937, 5953, 6108, 6159, 6300
    ];

    public static readonly IReadOnlyList<GraphKey> SinglesAndDoubles = [new(Mark.Bar, "Singles", Singles), new(Mark.Split, "Doubles", Doubles)];

    public static readonly IReadOnlyList<GraphKey> AndTheWaitingRoom = [.. SinglesAndDoubles, new(Mark.Faint, "Waiting room")];

    public static readonly Axis Worth = new() { Write = Written.Cents, Name = "PUMBILITY" };

    public static readonly IReadOnlyList<GraphBar> YourFifty = Best(10);

    public static readonly IReadOnlyList<GraphBar> AndSixOutside =
    [
        .. Best(25), .. SampleScores.All.Where(score => score is { Rank: null, Worth: not null }).OrderByDescending(score => score.Worth).Take(6).Select((score, at) => Worthy(score, YourFifty.Count + at + 1, "") with { Off = true })
    ];

    public static readonly IReadOnlyList<GraphBar> ByLevel = Enumerable.Range(20, 7).Select(level => new GraphBar($"{level}") { Name = $"Level {level}", Parts = [new(HowMany(ChartType.Single, level), Singles), new(HowMany(ChartType.Double, level), Doubles)] }).ToArray();

    public static readonly IReadOnlyList<GraphBar> ByGrade = SampleFolders.S21.Grades.OrderByDescending(part => part.Key).Select(part => new GraphBar(part.Key.GetName(), part.Value, $"grade-{part.Key.ToString().ToLowerInvariant()}")).ToArray();

    public static readonly IReadOnlyList<GraphBar> YourFolders = new[] { SampleFolders.S20, SampleFolders.S21, SampleFolders.S22, SampleFolders.S23, SampleFolders.S24, SampleFolders.S25, SampleFolders.S26 }.Select(Folder).ToArray();

    public static readonly IReadOnlyList<GraphBar> OfAHundred = new (int Level, int[] Passes)[]
        {
            (16, [46, 33, 11, 7, 3]), (17, [40, 35, 13, 8, 4]), (18, [34, 37, 15, 9, 5]), (19, [28, 38, 18, 10, 6]), (20, [22, 39, 20, 12, 7]), (21, [17, 39, 22, 14, 8]), (22, [13, 38, 24, 16, 9]), (23, [10, 34, 26, 19, 11]), (24, [7, 30, 28, 22, 13])
        }
        .Select(each => new GraphBar($"{each.Level}") { Name = $"Level {each.Level}", Parts = each.Passes.Zip(Buckets, (passes, bucket) => new GraphPart(passes, bucket.Color)).ToArray() }).ToArray();

    public static readonly IReadOnlyList<GraphKey> ScoresOfAHundred = Buckets.Select(bucket => new GraphKey(Mark.Bar, bucket.Scores, bucket.Color)).ToArray();

    public static readonly IReadOnlyList<GraphBar> LuziasWeek = new[] { ("Thu", 2), ("Fri", 4), ("Sat", 49), ("Sun", 3), ("Mon", 0), ("Tue", 2), ("Wed", 4) }.Select(day => new GraphBar(day.Item1, day.Item2)).ToArray();

    public static readonly IReadOnlyList<GraphBar> TwoNights = [.. ChartsOf("You", "Your", "you", YourNight), .. ChartsOf("TWISTR", "TWISTR’s", Quiet, TheirNight)];

    public static readonly Axis OfTheRun = new(0, 6300) { Write = Written.Time, Marks = [new(0, "0:00"), new(1800, "0:30"), new(3600, "1:00"), new(5400, "1:30")], Name = "From and to" };

    private static GraphBar[] Best(int namedEvery) => SampleScores.TopFifty.Select((score, at) => Worthy(score, at + 1, at == 0 || (at + 1) % namedEvery == 0 ? $"#{at + 1}" : "")).ToArray();

    private static GraphBar Worthy(SampleScore score, int place, string label) => new(label, score.Worth!.Value, score.Chart.Type == ChartType.Single ? Singles : Doubles) { Name = $"#{place} {score.Name}" };

    private static int HowMany(ChartType type, int level) => SampleScores.TopFifty.Count(score => score.Chart.Type == type && score.Chart.Level == level);

    private static GraphBar Folder(SampleFolder folder)
    {
        var passed = folder.Grades.Values.Sum();
        var byGrade = folder.Grades.OrderByDescending(part => part.Key).Select(part => new GraphPart(part.Value, $"grade-{part.Key.ToString().ToLowerInvariant()}"));
        return new GraphBar($"{folder.Level}") { Name = $"Single {folder.Level}", Parts = passed < folder.Charts ? [.. byGrade, new GraphPart(folder.Charts - passed)] : [.. byGrade], AmountWords = $"{passed} of {folder.Charts}", Lamp = passed == folder.Charts };
    }

    private static IEnumerable<GraphBar> ChartsOf(string player, string whose, string color, int[] night) =>
        night.Chunk(2).Select((chart, at) => new GraphBar(player, chart[1], color) { Start = chart[0], Name = $"{whose} chart {at + 1}" });
}
