namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlPlace(int From, int To);

internal readonly record struct PqlAtom(PqlLevel? Level, decimal Number, string? Name, string? Spelled = null)
{
    public static PqlAtom Of(PqlLevel level)
    {
        return new PqlAtom(level, 0, null);
    }

    public static PqlAtom Of(decimal number)
    {
        return new PqlAtom(null, number, null);
    }

    public static PqlAtom Of(string name)
    {
        return new PqlAtom(null, 0, name);
    }
}

internal sealed record PqlValue(PqlAtom First, PqlAtom? Last = null)
{
    public static readonly PqlValue Unknown = new(default(PqlAtom)) { IsNone = true };

    public static readonly PqlValue Anything = new(PqlAtom.Of("%"));

    public bool IsNone { get; init; }

    public bool IsASpan => Last != null;

    public bool IsAWholeSide => Last == null && First.Level is { IsWholeSide: true };

    public PqlPlace Place { get; init; }

    public bool IsNeat { get; init; }

    public bool HasNoSide { get; init; }

    public bool WasRewritten { get; init; }

    public (PqlPlace First, PqlPlace Last)? Ends { get; init; }

    public string? AsTyped { get; init; }
}

internal sealed record PqlJoin(bool IsAnd, PqlPlace Place, bool IsMissing = false)
{
    public const string And = "and";
    public const string Or = "or";

    public string Written => IsAnd ? And : Or;
}

internal abstract class PqlNode
{
    public PqlPlace Place { get; set; }
}

internal sealed class PqlUnread : PqlNode;

internal sealed class PqlTrace(PqlField field, PqlPlace place)
{
    public PqlField Field { get; } = field;

    public PqlPlace Place { get; set; } = place;

    public PqlPlace? FieldPlace { get; init; }

    public PqlOp Op { get; set; }

    public PqlPlace? SignPlace { get; set; }

    public PqlPlace? ListPlace { get; set; }

    public IReadOnlyList<PqlValue> Values { get; set; } = [];

    public bool HasFailed { get; set; }
}

internal sealed class PqlCondition(PqlField field, PqlOp op, IReadOnlyList<PqlValue> values) : PqlNode
{
    public PqlField Field { get; } = field;

    public PqlOp Op { get; set; } = op;

    public IReadOnlyList<PqlValue> Values { get; set; } = values;

    public PqlTrace? Trace { get; set; }

    public bool AsksWhetherKnown => Op is PqlOp.Like or PqlOp.NotLike && Values[0].First.Name?.Trim() == "%";
}

internal sealed class PqlNot(PqlNode of) : PqlNode
{
    public PqlNode Of { get; } = of;

    public PqlPlace WordPlace { get; init; }
}

internal sealed class PqlGroup(IReadOnlyList<PqlNode> items, IReadOnlyList<PqlJoin> joins) : PqlNode
{
    public IReadOnlyList<PqlNode> Items { get; } = items;

    public IReadOnlyList<PqlJoin> Joins { get; } = joins;

    public bool HasItsBrackets { get; init; }

    public bool IsRewritten { get; init; }

    public bool Mixes => Joins.Select(join => join.IsAnd).Distinct().Count() > 1;
}

internal static class PqlTree
{
    public static PqlNode Bare(PqlNode node)
    {
        while (node is PqlGroup { Items.Count: 1 } group) node = group.Items[0];
        return node;
    }

    public static IEnumerable<PqlCondition> ConditionsOf(PqlNode? node)
    {
        return node switch
        {
            PqlCondition condition => [condition],
            PqlNot not => ConditionsOf(not.Of),
            PqlGroup group => group.Items.SelectMany(ConditionsOf),
            _ => []
        };
    }

    public static PqlNode? WithoutTheUnread(PqlNode? node)
    {
        return Keep(node, _ => true);
    }

    public static PqlNode? Keep(PqlNode? node, Func<PqlCondition, bool> counts)
    {
        switch (node)
        {
            case PqlCondition condition:
                return counts(condition) ? node : null;
            case PqlNot not:
                return Keep(not.Of, counts) is { } of
                    ? new PqlNot(of) { Place = not.Place, WordPlace = not.WordPlace }
                    : null;
            case PqlGroup group:
                var items = new List<PqlNode>();
                var joins = new List<PqlJoin>();
                for (var i = 0; i < group.Items.Count; i++)
                {
                    if (Keep(group.Items[i], counts) is not { } item) continue;
                    if (items.Count > 0) joins.Add(group.Joins[i - 1]);
                    items.Add(item);
                }

                return items.Count == 0
                    ? null
                    : new PqlGroup(items, joins)
                    {
                        Place = group.Place, HasItsBrackets = group.HasItsBrackets, IsRewritten = group.IsRewritten
                    };
            default:
                return null;
        }
    }

    public static IEnumerable<PqlPlace> UnreadPlaces(PqlNode? node)
    {
        return node switch
        {
            PqlUnread => [node.Place],
            PqlNot not => UnreadPlaces(not.Of),
            PqlGroup group => group.Items.SelectMany(UnreadPlaces),
            _ => []
        };
    }

    public static IReadOnlyList<PqlNode> BetweenTheOuterAnds(PqlNode? tree)
    {
        if (tree == null) return [];
        var node = tree is PqlGroup { HasItsBrackets: false } ? tree : Bare(tree);
        if (node is not PqlGroup group) return [node];

        var parts = new List<PqlNode> { group.Items[0] };
        for (var i = 1; i < group.Items.Count; i++)
        {
            if (!group.Joins[i - 1].IsAnd)
            {
                var together = new PqlGroup(group.Items.Take(i + 1).ToArray(), group.Joins.Take(i).ToArray())
                    { Place = new PqlPlace(group.Items[0].Place.From, group.Items[i].Place.To) };
                parts.Clear();
                parts.Add(together);
                continue;
            }

            parts.Add(group.Items[i]);
        }

        return parts;
    }
}
