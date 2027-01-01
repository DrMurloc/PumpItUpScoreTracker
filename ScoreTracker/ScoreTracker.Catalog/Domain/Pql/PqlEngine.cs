namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlEngine(PqlMixes mixes, PqlPlayer player, PqlChartSet? among = null)
{
    private readonly Dictionary<PqlField, PqlColumn> _aboutThePlayer = new();

    public PqlChartSet All { get; } = among?.And(mixes.All) ?? mixes.All;

    public PqlChartSet Find(PqlNode? node)
    {
        return Find(node, Find);
    }

    public PqlChartSet Find(PqlNode? node, Func<PqlCondition, PqlChartSet> find)
    {
        return node switch
        {
            null => All,
            PqlCondition condition => find(condition),
            PqlNot not => All.Without(Find(not.Of, find)),
            PqlGroup group => Find(group, find),
            _ => throw new InvalidOperationException("Only a filter that could be read finds charts.")
        };
    }

    public PqlChartSet Find(PqlCondition condition)
    {
        if (condition.Op.LeavesOut())
            return All.Without(Find(new PqlCondition(condition.Field, condition.Op.Opposite()!.Value, condition.Values)));
        if (condition.AsksWhetherKnown) return Known(condition.Field);
        if (condition.Field.Kind == PqlKind.Level) return Levels(condition).And(All);

        var column = Column(condition.Field);
        var found = (condition.Field.SpanOf != null ? Numbers(condition, column) : Names(condition, column)).And(All);
        return condition.Values.Any(value => value.IsNone) ? found.Or(All.Without(column.Known)) : found;
    }

    public PqlChartSet Known(PqlField field)
    {
        return field.Kind == PqlKind.Level ? All : Column(field).Known.And(All);
    }

    public PqlColumn Column(PqlField field)
    {
        if (!field.AboutThePlayer) return mixes.Column(field);
        if (!_aboutThePlayer.TryGetValue(field, out var column))
            _aboutThePlayer[field] = column = new PqlColumn(field, mixes.Charts, player, All);
        return column;
    }

    private static PqlChartSet Find(PqlGroup group, Func<PqlNode, PqlChartSet> find)
    {
        var found = find(group.Items[0]);
        for (var i = 1; i < group.Items.Count; i++)
        {
            var next = find(group.Items[i]);
            found = group.Joins[i - 1].IsAnd ? found.And(next) : found.Or(next);
        }

        return found;
    }

    private PqlChartSet Find(PqlGroup group, Func<PqlCondition, PqlChartSet> find)
    {
        return Find(group, item => Find(item, find));
    }

    private PqlChartSet Levels(PqlCondition condition)
    {
        return PqlChartSet.Any(mixes.Charts.Count, condition.Values.SelectMany(value =>
        {
            var side = value.First.Level!.Value.Side;
            var levels = mixes.ByLevel(condition.Field)
                .Where(level => side.Finds(level.Level.Side) && Fits(level.Level.Number!.Value, condition.Op, value))
                .Select(level => level.Charts);
            if (side.OneType() is not { } type) return levels;
            return mixes.Of(type) is { } those ? levels.Select(level => level.And(those)) : [];
        }));
    }

    private static bool Fits(int level, PqlOp op, PqlValue value)
    {
        if (value.First.Level!.Value.Number is not { } number) return true;
        return op switch
        {
            PqlOp.Above => level > number,
            PqlOp.AtLeast => level >= number,
            PqlOp.Below => level < number,
            PqlOp.AtMost => level <= number,
            _ => level >= number && level <= (value.Last?.Level!.Value.Number ?? number)
        };
    }

    private static PqlChartSet Numbers(PqlCondition condition, PqlColumn column)
    {
        var spans = condition.Values.Where(value => !value.IsNone)
            .Select(value => (Low: (double)value.First.Number, High: (double)(value.Last ?? value.First).Number))
            .ToArray();
        return PqlChartSet.Of(column.Size, condition.Op switch
        {
            PqlOp.Above => chart => column.GoesAbove(chart, spans[0].Low),
            PqlOp.AtLeast => chart => column.Meets(chart, spans[0].Low, double.MaxValue),
            PqlOp.Below => chart => column.GoesBelow(chart, spans[0].Low),
            PqlOp.AtMost => chart => column.Meets(chart, double.MinValue, spans[0].Low),
            _ => chart => Array.Exists(spans, span => column.Meets(chart, span.Low, span.High))
        });
    }

    private PqlChartSet Names(PqlCondition condition, PqlColumn column)
    {
        var values = condition.Values.Where(value => !value.IsNone).ToArray();
        if (condition.Op.AsksForAPiece())
        {
            var piece = PqlText.Fold(values[0].First.Name!);
            return PqlChartSet.Of(column.Size, column.ByName.Where(name => condition.Op == PqlOp.Contains
                    ? name.Key.Contains(piece, StringComparison.Ordinal)
                    : PqlPattern.Fits(name.Key, piece))
                .Select(name => name.Value));
        }

        if (condition.Field != PqlFields.Version)
            return Called(condition.Op, values, column, mixes.Words.ValuesOf(condition.Field));
        return PqlChartSet.Any(column.Size, mixes.Each.Select(mix =>
            Called(condition.Op, values, column, mixes.VersionsOf(mix)).And(mixes.On(mix))));
    }

    private static PqlChartSet Called(PqlOp op, IReadOnlyList<PqlValue> values, PqlColumn column, PqlValues? inOrder)
    {
        return PqlChartSet.Of(column.Size, values.SelectMany(value => Wanted(op, value, inOrder))
            .Select(name => column.ChartsCalled(PqlText.Same(name))));
    }

    private static IEnumerable<string> Wanted(PqlOp op, PqlValue value, PqlValues? inOrder)
    {
        string Here(PqlAtom atom) => inOrder?.Find(atom.Name!) ?? atom.Name!;
        var (first, last) = (Here(value.First), Here(value.Last ?? value.First));
        if (!op.NeedsAnOrder() && !value.IsASpan) return [first];
        if (!inOrder!.IsHere(first) || !inOrder.IsHere(last)) return [];
        var (one, other) = (inOrder.RankOf(first), inOrder.RankOf(last));
        var (from, to) = (Math.Min(one, other), Math.Max(one, other));
        return inOrder.All.Where((_, rank) => op switch
        {
            PqlOp.Above => rank > from,
            PqlOp.AtLeast => rank >= from,
            PqlOp.Below => rank < from,
            PqlOp.AtMost => rank <= from,
            _ => rank >= from && rank <= to
        });
    }
}

internal static class PqlPattern
{
    public static bool Fits(string name, string pattern)
    {
        int at = 0, inPattern = 0, afterAny = -1, tryFrom = 0;
        while (at < name.Length)
            if (inPattern < pattern.Length && pattern[inPattern] == '%')
            {
                afterAny = ++inPattern;
                tryFrom = at;
            }
            else if (inPattern < pattern.Length && (pattern[inPattern] == '_' || pattern[inPattern] == name[at]))
            {
                at++;
                inPattern++;
            }
            else if (afterAny >= 0)
            {
                at = ++tryFrom;
                inPattern = afterAny;
            }
            else
            {
                return false;
            }

        while (inPattern < pattern.Length && pattern[inPattern] == '%') inPattern++;
        return inPattern == pattern.Length;
    }
}
