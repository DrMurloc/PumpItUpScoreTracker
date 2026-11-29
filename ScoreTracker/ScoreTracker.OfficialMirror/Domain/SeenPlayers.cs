namespace ScoreTracker.OfficialMirror.Domain;

internal static class SeenPlayers
{
    public static IReadOnlyCollection<int> ToCheck(IReadOnlyList<PlacementRow> current,
        IReadOnlyList<PlacementRow>? previous)
    {
        var lastWeek = Ids(previous);
        return current.Select(p => p.PlayerId).Where(id => !lastWeek.Contains(id)).Distinct().ToArray();
    }

    public static IReadOnlySet<int> Combine(IReadOnlyList<PlacementRow>? previous, IReadOnlySet<int> seenEarlier)
    {
        var seen = Ids(previous);
        seen.UnionWith(seenEarlier);
        return seen;
    }

    private static HashSet<int> Ids(IReadOnlyList<PlacementRow>? placements) =>
        placements?.Select(p => p.PlayerId).ToHashSet() ?? new HashSet<int>();
}
