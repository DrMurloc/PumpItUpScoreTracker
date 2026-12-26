using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Storybook;

public static class SampleSearch
{
    private static readonly PlayerCard[] People =
    [
        SamplePlayers.Nightjar, SamplePlayers.Zeromiss, SamplePlayers.Haneul, SamplePlayers.Twistr, SamplePlayers.Neonpad, SamplePlayers.Luzia, SamplePlayers.Kaiju7, SamplePlayers.Brackets, SamplePlayers.Mateo,
        SamplePlayers.Solene, SamplePlayers.Wolfgait, SamplePlayers.Pepperjack, SamplePlayers.Kiri, SamplePlayers.Rocio, SamplePlayers.Maplebar, SamplePlayers.Halfdouble, SamplePlayers.Dewi, SamplePlayers.Narae,
        SamplePlayers.Quadrant, SamplePlayers.LongestName, SamplePlayers.Padawan, SamplePlayers.Otterpop, SamplePlayers.Marisol, SamplePlayers.Holdtight, SamplePlayers.Jonas
    ];

    private static readonly Chart[] EveryChart = SampleScores.All.Select(score => score.Chart).OrderBy(chart => $"{chart.Song.Name}", StringComparer.OrdinalIgnoreCase).ThenBy(chart => chart.Type).ThenBy(chart => (int)chart.Level).ToArray();

    private static readonly (string Name, string Of, int First, int Step)[] Titles =
    [
        ("BRONZE", "PUMBILITY", 10000, 500), ("SILVER", "PUMBILITY", 12500, 500), ("GOLD", "PUMBILITY", 15000, 200), ("PLATINUM", "PUMBILITY", 16000, 200), ("DIAMOND", "PUMBILITY", 17000, 200),
        ("RED BERYL", "PUMBILITY", 18000, 200), ("ALEXANDRITE", "PUMBILITY", 19000, 200)
    ];

    private static readonly (string Name, int Asks, string Of)[] LastTitles = [("ABYSS ABSOLUTE", 20000, "PUMBILITY"), ("SINGLE MASTER", 19000, "Singles"), ("DOUBLE MASTER", 19500, "Doubles")];

    public static Found<Chart> Of(Chart chart, MixEnum mix) => new(chart, FoundKind.Chart, chart.Song.Name) { Mix = mix };

    public static Found<PlayerCard> Of(PlayerCard player)
    {
        var entry = SampleRanking.Of(player);
        return new Found<PlayerCard>(player, FoundKind.Player, player.Name) { Also = player == SamplePlayers.Jonas ? "KELLERKIND" : null, Note = $"#{entry.Place:N0} in the world", Mark = entry.Mark };
    }

    public static Func<string, CancellationToken, Task<IReadOnlyList<Found<Chart>>>> Charts(MixEnum mix) => (words, _) => Task.FromResult(Closest.Among(EveryChart.Select(chart => Of(chart, mix)), words));

    public static Task<IReadOnlyList<Found<PlayerCard>>> Players(string words, CancellationToken cancel) => Task.FromResult(Closest.Among(People.Select(Of), words));

    public static Task<IReadOnlyList<Found<string>>> Artists(string words, CancellationToken cancel) => Task.FromResult(Closest.Among(
        EveryChart.GroupBy(chart => $"{chart.Song.Artist}").Select(artist => new Found<string>(artist.Key, FoundKind.Plain, artist.Key) { End = Counted(artist.Count()) }), words));

    public static Func<string, CancellationToken, Task<IReadOnlyList<Found<object>>>> Everything(MixEnum mix) => (words, _) => Task.FromResult(Closest.Among(
    [
        .. EveryChart.Select(chart => new Found<object>(chart, FoundKind.Chart, chart.Song.Name) { Mix = mix, Group = "Charts" }),
        .. People.Append(SamplePlayers.Sndboard).Select(Of).Select(found => new Found<object>(found.Item, found.Kind, found.Name) { Also = found.Also, Note = found.Note, Mark = found.Mark, Group = found.Item == SamplePlayers.Sndboard ? "Board players" : "Players" }),
        .. Titles.SelectMany(ladder => Enumerable.Range(0, 5).Select(step => (Name: $"{ladder.Name} LV.{step + 1}", Asks: ladder.First + step * ladder.Step, ladder.Of))).Concat(LastTitles)
            .Select(title => new Found<object>(title.Name, FoundKind.Title, title.Name) { Note = $"{title.Asks:N0} {title.Of}", Group = "Titles" })
    ], words));

    public static int CountBy(IEnumerable<string> artists) => EveryChart.Count(chart => artists.Contains($"{chart.Song.Artist}"));

    public static string Counted(int charts) => charts == 1 ? "1 chart" : $"{charts} charts";
}
