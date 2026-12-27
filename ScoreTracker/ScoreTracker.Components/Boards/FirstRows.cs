namespace ScoreTracker.Components;

internal sealed class FirstRows<T> where T : BoardEntry
{
    private readonly PlayerGroups _groups;
    private readonly IReadOnlyDictionary<string, T[]> _rows;
    private readonly IReadOnlyDictionary<string, HashSet<object>> _first;
    private readonly IReadOnlyList<(int Players, string Group)> _between;

    public FirstRows(PlayerGroups groups, IReadOnlyCollection<T> rows, int many, Func<T, bool> isYou)
    {
        _groups = groups;
        _rows = groups.All.ToDictionary(group => group.Id, group => rows.Where(row => groups.Has(row, group)).ToArray());
        _first = _rows.ToDictionary(group => group.Key, group => group.Value.Where((row, at) => at < many || isYou(row)).ToHashSet<object>(ReferenceEqualityComparer.Instance));
        _between = _rows.Select(group => (Array.FindIndex(group.Value, row => isYou(row)) - many, group.Key)).Where(gap => gap.Item1 > 0).ToArray();
    }

    public IEnumerable<(int Players, IReadOnlyDictionary<string, object> Whose)> BetweenThemAndYou => _between.GroupBy(gap => gap.Players, gap => gap.Group).Select(gap => (gap.Key, _groups.Only(gap, [])));

    public bool Has(T row) => _first.Values.Any(rows => rows.Contains(row));

    public IReadOnlyDictionary<string, object>? WhoseIs(T row)
    {
        var all = _rows.Where(group => Array.Exists(group.Value, each => ReferenceEquals(each, row))).Select(group => group.Key).ToArray();
        var first = all.Where(group => _first[group].Contains(row)).ToArray();
        return first.Length < all.Length ? _groups.Only(first, all) : all.Length < _groups.All.Count ? _groups.Only(all) : null;
    }
}
