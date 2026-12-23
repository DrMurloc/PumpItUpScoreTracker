using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Leaderboards.Domain;

internal static class Climbing
{
    private const int MostListed = 6;
    private const int MostFromOneBoard = 2;

    public static IReadOnlyList<Climb> SinceMonday(IEnumerable<RankedBoard> boards)
    {
        var listed = new List<Climb>();
        foreach (var climb in SteepestFirst(boards))
        {
            if (listed.Count == MostListed) break;
            if (listed.Any(c => c.Row.Player.Id == climb.Row.Player.Id)) continue;
            if (listed.Count(c => c.Board == climb.Board) == MostFromOneBoard) continue;

            listed.Add(climb);
        }

        return listed.OrderByDescending(c => c.PlacesGained).ToArray();
    }

    private static IEnumerable<Climb> SteepestFirst(IEnumerable<RankedBoard> boards)
    {
        return boards
            .SelectMany(board => board.Rows.Where(row => row.PlaceOnMonday > row.Place)
                .Select(row => (Climb: new Climb(board.Board, row, row.PlaceOnMonday!.Value - row.Place),
                    Players: board.Rows.Count)))
            .OrderByDescending(c => (double)c.Climb.PlacesGained / c.Players)
            .ThenBy(c => c.Climb.Row.Place)
            .Select(c => c.Climb);
    }
}
