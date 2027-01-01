namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlColumn
{
    private static readonly int[] NoCharts = [];

    private readonly double[] _lows = [];
    private readonly double[] _highs = [];
    private readonly Dictionary<string, int[]> _byName = new(StringComparer.Ordinal);

    public PqlColumn(PqlField field, IReadOnlyList<PqlChart> charts, PqlPlayer player, PqlChartSet? among = null)
    {
        Size = charts.Count;
        if (field.NamesOf is { } namesOf)
        {
            var written = new Dictionary<string, List<int>>(StringComparer.Ordinal);
            var known = new bool[Size];
            for (var chart = 0; chart < Size; chart++)
            {
                if (among?.Holds(chart) == false || namesOf(new PqlRow(charts[chart], player)) is not { } names) continue;
                known[chart] = true;
                foreach (var name in names)
                    if (written.TryGetValue(name, out var those)) those.Add(chart);
                    else written[name] = [chart];
            }

            Written = written.Keys;
            Known = PqlChartSet.Of(Size, chart => known[chart]);
            foreach (var same in written.GroupBy(name => PqlText.Same(name.Key), StringComparer.Ordinal))
                _byName[same.Key] = same.SelectMany(name => name.Value).ToArray();
            return;
        }

        (_lows, _highs) = (new double[Size], new double[Size]);
        for (var chart = 0; chart < Size; chart++)
        {
            var span = among?.Holds(chart) == false ? null : field.SpanOf!(new PqlRow(charts[chart], player));
            _lows[chart] = span is { } known ? (double)known.Low : double.NaN;
            _highs[chart] = span is { } reached ? (double)reached.High : double.NaN;
        }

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
