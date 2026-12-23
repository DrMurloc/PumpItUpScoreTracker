using ScoreTracker.Domain.Services;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class SupplementMerge
{
    public static IReadOnlyList<PlacementRow> RowsToStore(int leaderboardId,
        IReadOnlyList<PlacementRow> official, IReadOnlyList<(int PlayerId, decimal Score)> ledger)
    {
        var listed = official.Select(r => r.PlayerId).ToHashSet();

        var candidates = ledger
            .Where(l => !listed.Contains(l.PlayerId))
            .Select(l => new PlacementRow(leaderboardId, l.PlayerId, 0, l.Score, true));

        return MergedBoard(official.Concat(candidates))
            .Where(r => r.IsSupplemented)
            .ToArray();
    }

    public static IReadOnlyList<PlacementRow> MergedBoard(IEnumerable<PlacementRow> rows) =>
        Rank(Collapse(rows));

    public static IReadOnlyList<PlacementRow> MergedBoards(IEnumerable<PlacementRow> rows) =>
        rows.GroupBy(r => r.LeaderboardId)
            .SelectMany(MergedBoard)
            .ToArray();

    public static IReadOnlyList<PlacementDetail> MergedBoards(IEnumerable<PlacementDetail> rows) =>
        rows.GroupBy(r => r.LeaderboardId)
            .SelectMany(board => Placements.Olympic(
                    board.GroupBy(r => r.PlayerId)
                        .Select(g => g.OrderByDescending(r => r.Score).ThenBy(r => r.IsSupplemented).First())
                        .OrderBy(r => r.IsSupplemented).ThenBy(r => r.PlayerId),
                    r => r.Score)
                .Select(x => x.Item with { Place = x.Place }))
            .ToArray();

    public static IReadOnlyList<PlacementRow> Collapse(IEnumerable<PlacementRow> rows) =>
        rows.GroupBy(r => r.PlayerId)
            .Select(g => g.OrderByDescending(r => r.Score).ThenBy(r => r.IsSupplemented).First())
            .ToArray();

    public static IReadOnlyList<PlacementRow> Rank(IEnumerable<PlacementRow> collapsed) =>
        Placements.Olympic(
                collapsed.OrderBy(r => r.IsSupplemented).ThenBy(r => r.PlayerId),
                r => r.Score)
            .Select(x => x.Item with { Place = x.Place })
            .ToArray();

    public static int RowsAboveOfficialTail(IReadOnlyList<PlacementRow> merged)
    {
        var lastOfficial = merged.Where(r => !r.IsSupplemented).Select(r => (int?)r.Place).Max();
        return lastOfficial == null
            ? merged.Count(r => r.IsSupplemented)
            : merged.Count(r => r.IsSupplemented && r.Place < lastOfficial);
    }
}
