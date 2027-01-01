namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlColumn
{
    private static readonly int[] NoCharts = [];

    private readonly double[] _lows = [];
    private readonly double[] _highs = [];
    private readonly Dictionary<string, int[]> _byName = new(StringComparer.Ordinal);

    public PqlColumn(PqlField field, IReadOnlyList<PqlRow> rows)
    {
        Size = rows.Count;
        if (field.NamesOf is { } namesOf)
        {
            var written = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var known = new bool[Size];
            for (var chart = 0; chart < Size; chart++)
            {
                if (namesOf(rows[chart]) is not { } names) continue;
                known[chart] = true;
                foreach (var name in names)
                    if (written.TryGetValue(name, out var charts)) charts.Add(chart);
                    else written[name] = [chart];
            }

            Written = written.Keys;
            Known = PqlChartSet.Of(Size, chart => known[chart]);
            foreach (var same in written.GroupBy(name => PqlText.Same(name.Key), StringComparer.Ordinal))
                _byName[same.Key] = same.SelectMany(name => name.Value).ToArray();
            return;
        }

        var spans = rows.Select(field.SpanOf!).ToArray();
        _lows = spans.Select(span => span is { } known ? (double)known.Low : double.NaN).ToArray();
        _highs = spans.Select(span => span is { } known ? (double)known.High : double.NaN).ToArray();
        Known = PqlChartSet.Of(Size, chart => !double.IsNaN(_lows[chart]));
    }

    public int Size { get; }

    public PqlChartSet Known { get; }

    public IReadOnlyCollection<string> Written { get; } = [];

    public IReadOnlyDictionary<string, int[]> ByName => _byName;

    public int[] ChartsCalled(string folded)
    {
        return _byName.GetValueOrDefault(folded, NoCharts);
    }

    public double Low(int chart)
    {
        return _lows[chart];
    }

    public double High(int chart)
    {
        return _highs[chart];
    }

    public bool Meets(int chart, double low, double high)
    {
        return _highs[chart] >= low && _lows[chart] <= high;
    }

    public bool GoesAbove(int chart, double number)
    {
        return _highs[chart] > number;
    }

    public bool GoesBelow(int chart, double number)
    {
        return _lows[chart] < number;
    }
}
