namespace ScoreTracker.Components;

internal sealed class BarSet
{
    private const int MostWithRoom = 24;

    public BarSet(IReadOnlyList<GraphBar>? bars, bool areLying)
    {
        All = bars ?? [];
        AreMany = All.Count > MostWithRoom;
        AreSpans = All.Any(bar => bar.Start != null);
        HaveParts = All.Any(bar => bar.Parts.Count > 0);
        AreEven = HaveParts && All.Count > 2 && All.All(bar => bar.Sum.Equals(All[0].Sum));
        GoBothWays = areLying && All.Any(bar => bar.UnderZero > 0);
        Rows = areLying ? InRows(All) : [];
        AreBlocks = Rows.Any(row => row.Any(line => line.Count > 1));
        ArePairs = !AreBlocks && Rows.Any(row => row.Count > 1);
    }

    public IReadOnlyList<GraphBar> All { get; }

    public bool AreMany { get; }

    public bool AreSpans { get; }

    public bool HaveParts { get; }

    public bool AreEven { get; }

    public bool GoBothWays { get; }

    public IReadOnlyList<IReadOnlyList<IReadOnlyList<int>>> Rows { get; }

    public bool AreBlocks { get; }

    public bool ArePairs { get; }

    public string NameOf(int at)
    {
        if (All[at].Name is { } name) return name;
        while (at > 0 && All[at].Label.Length == 0) at--;
        return All[at].Label;
    }

    private static List<List<List<int>>> InRows(IReadOnlyList<GraphBar> bars)
    {
        var rows = new List<List<List<int>>>();
        for (var at = 0; at < bars.Count; at++)
        {
            var (bar, before) = (bars[at], at > 0 ? bars[at - 1] : null);
            if (before == null || !BelongsTo(bars[rows[^1][0][0]], bar)) rows.Add([[at]]);
            else if (bar.Start >= before.Amount && before.Start != null) rows[^1][^1].Add(at);
            else rows[^1].Add([at]);
        }

        return rows;
    }

    private static bool BelongsTo(GraphBar first, GraphBar bar) => bar.Label.Length == 0 ? bar.Picture == null : bar.Label == first.Label;
}
