using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleStandings
{
    public static readonly PeerStanding Odin = Among("Odin D23", 6, [1, 2, 5, 3], [0, 0, 9, 0]) with { Broke = 2, OfficialAsOf = new DateTimeOffset(2026, 10, 18, 12, 0, 0, TimeSpan.Zero) };

    public static readonly PeerStanding PerfectGames = Among("The End of the World ft. Skizzo S20", 0, [0, 0, 0, 0], [0, 0, 0, 0]) with { PerfectGames = 12 };

    public static readonly PeerStanding NobodyYet = new(93, 0, 0,
        [new(PeerGroup.Rivals, "Rivals", 4, 0, 0), new(PeerGroup.Community, "NorCal Pump", 12, 0, 0), new(PeerGroup.Country, "United States", 39, 0, 0), new(PeerGroup.CompetitiveLevel, "Competitive level ±0.5", 60, 0, 0)]) { Broke = 4 };

    private static PeerStanding Among(string chart, int notPassed, int[] ofEach, int[] official)
    {
        var standing = SampleScores.Of(chart).Standing!;
        return standing with
        {
            Peers = standing.Passed + notPassed,
            Boards = standing.Boards.Select((board, at) => board with { Peers = board.Passed + ofEach[at], FromOfficialBoards = official[at] }).ToArray()
        };
    }
}
