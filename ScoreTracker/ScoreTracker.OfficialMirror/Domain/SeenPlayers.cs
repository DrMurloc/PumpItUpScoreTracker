namespace ScoreTracker.OfficialMirror.Domain;

internal static class SeenPlayers
{
    public static HashSet<int> OnChartBoards(IReadOnlyList<BoardDimension> boards,
        IReadOnlyList<PlacementRow>? placements)
    {
        var chartBoards = boards.Where(b => b.LeaderboardType == LeaderboardTypes.Chart).Select(b => b.Id)
            .ToHashSet();
        return (placements ?? Array.Empty<PlacementRow>()).Where(p => chartBoards.Contains(p.LeaderboardId))
            .Select(p => p.PlayerId).ToHashSet();
    }

    public static IReadOnlyCollection<int> ToCheck(IReadOnlyList<BoardDimension> boards,
        IReadOnlyList<PlacementRow> current, IReadOnlyList<PlacementRow>? previous)
    {
        return OnChartBoards(boards, current).Except(OnChartBoards(boards, previous)).ToArray();
    }

    public static IReadOnlySet<int> Combine(IReadOnlyList<BoardDimension> boards,
        IReadOnlyList<PlacementRow>? previous, IReadOnlySet<int> seenEarlier)
    {
        var seen = OnChartBoards(boards, previous);
        seen.UnionWith(seenEarlier);
        return seen;
    }
}
