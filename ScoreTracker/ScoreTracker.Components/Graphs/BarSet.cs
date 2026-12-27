namespace ScoreTracker.Components;

internal sealed class BarSet
{
    private const int MostWithRoom = 24;
    private const double Close = 1e-6;

    public BarSet(IReadOnlyList<GraphBar>? bars, bool areLying)
    {
        All = bars ?? [];
        AreMany = All.Count > MostWithRoom;
        AreSpans = All.Any(bar => bar.Start != null);
        HaveParts = All.Any(bar => bar.Parts.Count > 0);
        AreEven = HaveParts && All.Count > 2 && All.All(bar => bar is { AmountWords: null, AtLeast: false } && Math.Abs(bar.Sum - All[0].Sum) < Close && bar.Pieces.All(piece => piece.Color != null));
        GoBothWays = All.Any(bar => bar.Parts.Any(part => part.Amount < 0));
        if (GoBothWays && (!areLying || All.Any(bar => bar.Pieces.Count(piece => piece.Amount < 0) > 1 || bar.Pieces.Count(piece => piece.Amount > 0) > 1)))
            throw new InvalidOperationException("Bars that go both ways lie down, with one piece to each side.");
        Rows = areLying ? InRows(All) : [];
        AreBlocks = Rows.Any(row => row.Any(line => line.Count > 1));
        ArePairs = !AreBlocks && Rows.Any(row => row.Count > 1);
    }

    public IReadOnlyList<GraphBar> All { get; }

    public bool AreMany { get; }

    public bool AreSpans { get; }

    public bool HaveParts { get; }

    public IEnumerable<double> Numbers => All.SelectMany(bar => GoBothWays ? bar.Pieces.Select(piece => piece.Amount) : [bar.Sum, bar.Start ?? 0]).Where(number => number is not 0 && double.IsFinite(number));

    public IEnumerable<string> Colors => All.SelectMany(bar => bar.Pieces).Where(piece => piece.Amount is not 0).Select(piece => piece.Color).OfType<string>().Distinct();

    public bool AreEven { get; }

    public bool GoBothWays { get; }

    public IReadOnlyList<IReadOnlyList<IReadOnlyList<int>>> Rows { get; }

    public bool AreBlocks { get; }

    public bool ArePairs { get; }

    public string NameOf(int at) => All[at].Name ?? All[Rows.FirstOrDefault(row => row.Any(line => line.Contains(at)))?[0][0] ?? at].Label;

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
