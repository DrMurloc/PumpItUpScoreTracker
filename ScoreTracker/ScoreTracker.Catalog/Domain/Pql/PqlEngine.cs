namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlEngine(PqlMix mix, PqlPlayer player)
{
    private readonly Dictionary<PqlField, PqlColumn> _aboutThePlayer = new();

    public PqlChartSet Find(PqlNode? node)
    {
        return node switch
        {
            null => All(true),
            PqlCondition condition => Find(condition),
            PqlNot not => Find(not.Of).Not(),
            PqlGroup group => Find(group),
            _ => throw new InvalidOperationException("Only a filter that could be read finds charts.")
        };
    }

    public PqlChartSet Find(PqlCondition condition)
    {
        if (condition.Op.LeavesOut())
            return Find(new PqlCondition(condition.Field, condition.Op.Opposite()!.Value, condition.Values)).Not();
        if (condition.Field.Kind == PqlKind.Level)
            return condition.AsksWhetherKnown ? All(true) : Where(chart => FitsALevel(condition, chart));

        var column = Column(condition.Field);
        if (condition.AsksWhetherKnown) return Where(column.IsKnown);
        var known = condition.Field.SpanOf != null ? Numbers(condition, column) : Names(condition, column);
        return condition.Values.Any(value => value.IsNone)
            ? Where(chart => !column.IsKnown(chart) || known(chart))
            : Where(known);
    }

    private PqlChartSet Find(PqlGroup group)
    {
        var found = Find(group.Items[0]);
        for (var i = 1; i < group.Items.Count; i++)
        {
            var next = Find(group.Items[i]);
            found = group.Joins[i - 1].IsAnd ? found.And(next) : found.Or(next);
        }

        return found;
    }

    private PqlColumn Column(PqlField field)
    {
        if (!field.AboutThePlayer) return mix.Column(field);
        if (!_aboutThePlayer.TryGetValue(field, out var column))
            _aboutThePlayer[field] = column =
                new PqlColumn(field, mix.Charts.Select(chart => new PqlRow(chart, player)).ToArray());
        return column;
    }

    private PqlChartSet All(bool all)
    {
        return Where(_ => all);
    }

    private PqlChartSet Where(Func<int, bool> holds)
    {
        return PqlChartSet.Of(mix.Charts.Count, holds);
    }

    private bool FitsALevel(PqlCondition condition, int chart)
    {
        return condition.Values.Any(value =>
        {
            var asked = value.First.Level!.Value;
            if (!asked.Side.Holds(mix.Charts[chart].Chart.Type)) return false;
            if (asked.Number is not { } number) return true;
            var level = mix.Levels[chart].Number;
            return condition.Op switch
            {
                PqlOp.Above => level > number,
                PqlOp.AtLeast => level >= number,
                PqlOp.Below => level < number,
                PqlOp.AtMost => level <= number,
                _ => level >= number && level <= (value.Last?.Level!.Value.Number ?? number)
            };
        });
    }

    private static Func<int, bool> Numbers(PqlCondition condition, PqlColumn column)
    {
        var spans = condition.Values.Where(value => !value.IsNone)
            .Select(value => (Low: (double)value.First.Number, High: (double)(value.Last ?? value.First).Number))
            .ToArray();
        return condition.Op switch
        {
            PqlOp.Above => chart => column.GoesAbove(chart, spans[0].Low),
            PqlOp.AtLeast => chart => column.Meets(chart, spans[0].Low, double.MaxValue),
            PqlOp.Below => chart => column.GoesBelow(chart, spans[0].Low),
            PqlOp.AtMost => chart => column.Meets(chart, double.MinValue, spans[0].Low),
            _ => chart => Array.Exists(spans, span => column.Meets(chart, span.Low, span.High))
        };
    }

    private Func<int, bool> Names(PqlCondition condition, PqlColumn column)
    {
        var values = condition.Values.Where(value => !value.IsNone).ToArray();
        if (condition.Op == PqlOp.Contains)
        {
            var piece = PqlText.Fold(values[0].First.Name!);
            return chart => column.HoldsAny(chart, name => name.Contains(piece, StringComparison.Ordinal));
        }

        if (condition.Op == PqlOp.Like)
        {
            var pattern = PqlText.Fold(values[0].First.Name!);
            return chart => column.HoldsAny(chart, name => PqlPattern.Fits(name, pattern));
        }

        var wanted = values.SelectMany(value => Wanted(condition, value)).Select(PqlText.Same)
            .ToHashSet(StringComparer.Ordinal);
        return chart => column.HoldsAny(chart, wanted.Contains);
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
