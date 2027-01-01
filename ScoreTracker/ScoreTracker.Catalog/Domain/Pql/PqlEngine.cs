namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlEngine(PqlMix mix, PqlPlayer player)
{
    private readonly Dictionary<PqlField, PqlColumn> _aboutThePlayer = new();

    public PqlChartSet All { get; } = PqlChartSet.Of(mix.Charts.Count, _ => true);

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
            PqlNot not => Find(not.Of, find).Not(),
            PqlGroup group => Find(group, find),
            _ => throw new InvalidOperationException("Only a filter that could be read finds charts.")
        };
    }

    public PqlChartSet Find(PqlCondition condition)
    {
        if (condition.Op.LeavesOut())
            return Find(new PqlCondition(condition.Field, condition.Op.Opposite()!.Value, condition.Values)).Not();
        if (condition.Field.Kind == PqlKind.Level) return condition.AsksWhetherKnown ? All : Levels(condition);

        var column = Column(condition.Field);
        if (condition.AsksWhetherKnown) return column.Known;
        var found = condition.Field.SpanOf != null ? Numbers(condition, column) : Names(condition, column);
        return condition.Values.Any(value => value.IsNone) ? found.Or(column.Known.Not()) : found;
    }

    public PqlColumn Column(PqlField field)
    {
        if (!field.AboutThePlayer) return mix.Column(field);
        if (!_aboutThePlayer.TryGetValue(field, out var column))
            _aboutThePlayer[field] = column =
                new PqlColumn(field, mix.Charts.Select(chart => new PqlRow(chart, player)).ToArray());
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
        return PqlChartSet.Any(mix.Charts.Count, condition.Values.SelectMany(value =>
        {
            var asked = value.First.Level!.Value;
            if (asked.Side.OldName() is { } name)
                return mix.OldLevels.Where(level => level.Name == name && Fits(level.Number, condition.Op, value))
                    .Select(mix.In);
            var folders = mix.Folders.Where(folder => asked.Side.IsOn(folder.Side) && Fits(folder.Number, condition.Op, value))
                .Select(mix.In);
            if (asked.Side.OneType() is not { } type) return folders;
            return mix.Of(type) is { } those ? folders.Select(folder => folder.And(those)) : [];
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

        return PqlChartSet.Of(column.Size, values.SelectMany(value => Wanted(condition, value))
            .Select(name => column.ChartsCalled(PqlText.Same(name))));
    }

    private IEnumerable<string> Wanted(PqlCondition condition, PqlValue value)
    {
        var name = value.First.Name!;
        if (!condition.Op.NeedsAnOrder() && !value.IsASpan) return [name];
        var all = mix.Words.ValuesOf(condition.Field)!;
        var (from, to) = (all.RankOf(name), all.RankOf((value.Last ?? value.First).Name!));
        return all.All.Where((_, rank) => condition.Op switch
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
