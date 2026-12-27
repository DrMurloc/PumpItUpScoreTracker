using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Storybook.Examples.Time;

namespace ScoreTracker.Storybook;

public static class SampleOpenBoard
{
    public const string Country = "United States";

    private const double Minutes = 1 / 60d;
    private const int Day = 24;
    private const int Older = 33;
    private const int BestOlder = 984_527;
    private const int FromOneToTheNext = 1_373;

    public static readonly Chart Chart = SampleCharts.S("Digitalis", 21);

    public static readonly string Flag = SamplePlayers.FlagOf(Country);

    public static readonly IReadOnlyList<WeekEntry> Week =
    [
        On(1, SamplePlayers.Zeromiss, 991_726, 3 * Day), On(2, SamplePlayers.Twistr, 988_050, 17 * Minutes, PlayerMark.Rival), On(3, SamplePlayers.Haneul, 985_602, 4 * Day), On(4, SamplePlayers.Solene, 981_953, 15),
        On(5, SamplePlayers.Brackets, 976_238, Day + 9, PlayerMark.Both), On(6, SamplePlayers.Nightjar, 972_928, 2 * Day, PlayerMark.You), On(7, SamplePlayers.Otterpop, 966_481, 5.2, PlayerMark.Community),
        On(8, SamplePlayers.Pepperjack, 961_077, 2 * Day, PlayerMark.Country), On(9, SamplePlayers.Kaiju7, 957_340, 3 * Day), On(10, SamplePlayers.LongestName, 948_865, Day + 2, PlayerMark.Country),
        On(11, SamplePlayers.Padawan, 931_194, 4 * Day), On(12, SamplePlayers.Jonas, 902_416, 3 * Day) with { Score = new ScoreEntry(902_416, ScoreResult.Broken) }
    ];

    public static readonly IReadOnlyList<PlayerMark> Marks = Week.Select(entry => entry.Mark).ToArray();

    public static readonly IReadOnlyList<EarlierScore> Before = new[]
        {
            (SamplePlayers.Rocio, PlayerMark.Rival), (SamplePlayers.Marisol, PlayerMark.Community), (SamplePlayers.Nightjar, PlayerMark.You), (SamplePlayers.Halfdouble, PlayerMark.Country), (SamplePlayers.Holdtight, PlayerMark.Community)
        }
        .Concat(SampleRanking.All.Skip(100).Take(Older - 5).Select(entry => (entry.Player, PlayerMark.Community)))
        .Select((who, at) => new EarlierScore(who.Item1, PhoenixScore.From(BestOlder - at * FromOneToTheNext), Moments.Played.AddDays(-19 * at)) { Mark = who.Item2 }).ToArray();

    public static readonly IReadOnlyList<MonthKey> Month =
    [
        new("combined", "Combined") { Players = 164, YourPlace = 6, Leader = "ZEROMISS" }, new("singles", "Singles") { Players = 117, YourPlace = 12, Leader = "TWISTR" },
        new("doubles", "Doubles") { Players = 91, YourPlace = 27, Leader = "ZEROMISS" }, new("coop", "Co-op") { Players = 14, Leader = "Luzia" }
    ];

    public static readonly IReadOnlyList<MonthKey> MonthInGroups = Month.Select((key, at) => key with
    {
        InGroups = new Dictionary<string, MonthKey> { ["rivals"] = at == 3 ? new MonthKey(key.Id, key.Name) : key with { Players = 5, YourPlace = at + 1, Leader = at == 0 ? "NIGHTJAR" : "TWISTR" } }
    }).ToArray();

    public static readonly IReadOnlyList<MonthEntry> OfTheMonth = Week.Take(10).Select((entry, at) => new MonthEntry(entry.Player, 24.16 - at * .47, 5_236 - at * 471) { Place = at + 1, Mark = entry.Mark }).ToArray();

    public static readonly IReadOnlyList<Chart> Counted =
    [
        SampleCharts.Stager, Chart, SampleCharts.IoliteSky, SampleCharts.D("Viyella's Nightmare", 18), SampleCharts.S("8 6", 20)
    ];

    private static WeekEntry On(int place, PlayerCard player, int score, double hoursAgo, PlayerMark mark = PlayerMark.None) =>
        new(player, new ScoreEntry(score, SampleChartBoard.Likely(score)), hoursAgo) { Place = place, Mark = mark, Proof = ScoreProof.Imported };
}
