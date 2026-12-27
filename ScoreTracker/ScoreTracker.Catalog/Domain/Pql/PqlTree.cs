namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlPlace(int From, int To);

internal readonly record struct PqlAtom(PqlLevel? Level, decimal Number, string? Name)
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

internal sealed class PqlCondition(PqlField field, PqlOp op, IReadOnlyList<PqlValue> values) : PqlNode
{
    public PqlField Field { get; } = field;

    public PqlOp Op { get; set; } = op;

    public IReadOnlyList<PqlValue> Values { get; set; } = values;

    public PqlPlace FieldPlace { get; init; }

    public PqlPlace OpPlace { get; set; }

    public bool IsRewritten { get; set; }

    public bool AsksWhetherKnown => Op is PqlOp.Like or PqlOp.NotLike && Values[0].First.Name?.Trim() == "%";
}

internal sealed class PqlNot(PqlNode of) : PqlNode
{
    public PqlNode Of { get; } = of;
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
