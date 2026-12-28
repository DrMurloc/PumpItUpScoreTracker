using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlColumn
{
    private readonly string[]?[]? _names;
    private readonly double[] _lows = [];
    private readonly double[] _highs = [];

    public PqlColumn(PqlField field, IReadOnlyList<PqlRow> rows)
    {
        if (field.NamesOf is { } namesOf)
        {
            var folded = new Dictionary<string, string>(StringComparer.Ordinal);
            var alone = new Dictionary<string, string[]>(StringComparer.Ordinal);
            _names = rows.Select(row => namesOf(row) is { } names ? Folded(names, folded, alone) : null).ToArray();
            return;
        }

        var spans = rows.Select(field.SpanOf!).ToArray();
        _lows = spans.Select(span => span is { } known ? (double)known.Low : double.NaN).ToArray();
        _highs = spans.Select(span => span is { } known ? (double)known.High : double.NaN).ToArray();
    }

    public bool IsKnown(int chart)
    {
        return _names != null ? _names[chart] != null : !double.IsNaN(_lows[chart]);
    }

    public bool HoldsAny(int chart, Func<string, bool> fits)
    {
        foreach (var name in _names![chart] ?? [])
            if (fits(name)) return true;
        return false;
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

    private static string[] Folded(IReadOnlyList<string> names, Dictionary<string, string> folded,
        Dictionary<string, string[]> alone)
    {
        string One(string name)
        {
            return folded.TryGetValue(name, out var known) ? known : folded[name] = PqlText.Same(name);
        }

        if (names.Count > 1) return names.Select(One).ToArray();
        return alone.TryGetValue(names[0], out var shared) ? shared : alone[names[0]] = [One(names[0])];
    }
}

internal sealed class PqlMix
{
    private readonly IReadOnlyDictionary<PqlField, PqlColumn> _columns;

    public PqlMix(IReadOnlyList<PqlChart> charts, IReadOnlyList<string> versions, IReadOnlyList<string> skills)
    {
        Charts = charts;
        Levels = charts.Select(LevelOf).ToArray();
        var rows = charts.Select(chart => new PqlRow(chart, PqlPlayer.Nobody)).ToArray();
        _columns = PqlFields.All.Where(field => field is { AboutThePlayer: false, Kind: not PqlKind.Level })
            .ToDictionary(field => field, field => new PqlColumn(field, rows));
        Folders = Levels.Distinct().OrderBy(level => level.Side).ThenBy(level => level.Number).ToArray();
        Words = new PqlWords(versions, skills, charts.Select(chart => chart.Chart.Song.Name.ToString()),
            rows.SelectMany(row => PqlFields.Artist.NamesOf!(row) ?? []), LastOf(ChartTypeCategory.Single),
            LastOf(ChartTypeCategory.Double));
    }

    public IReadOnlyList<PqlChart> Charts { get; }

    public IReadOnlyList<(ChartTypeCategory Side, int Number)> Levels { get; }

    public IReadOnlyList<(ChartTypeCategory Side, int Number)> Folders { get; }

    public PqlWords Words { get; }

    public PqlColumn Column(PqlField field)
    {
        return _columns[field];
    }

    public static string CacheKey(MixEnum mix)
    {
        return CacheKeys.Mix("Pql", mix, "Facts");
    }

    private int LastOf(ChartTypeCategory side)
    {
        return Folders.Where(folder => folder.Side == side).Select(folder => folder.Number)
            .DefaultIfEmpty(PqlLevel.Highest).Max();
    }

    private static (ChartTypeCategory Side, int Number) LevelOf(PqlChart facts)
    {
        var chart = facts.Chart;
        var side = chart.Type.Category();
        return (side, side == ChartTypeCategory.CoOp ? chart.PlayerCount : (int)chart.Level);
    }
}
