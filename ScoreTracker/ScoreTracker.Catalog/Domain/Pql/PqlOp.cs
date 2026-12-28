namespace ScoreTracker.Catalog.Domain.Pql;

internal enum PqlOp
{
    Is,
    IsNot,
    In,
    NotIn,
    Above,
    AtLeast,
    Below,
    AtMost,
    Between,
    Contains,
    NotContains,
    Like,
    NotLike
}

internal static class PqlOps
{
    public static readonly IReadOnlyDictionary<PqlOp, string> Written = new Dictionary<PqlOp, string>
    {
        [PqlOp.Is] = "=",
        [PqlOp.IsNot] = "<>",
        [PqlOp.In] = "in",
        [PqlOp.NotIn] = "notin",
        [PqlOp.Above] = ">",
        [PqlOp.AtLeast] = ">=",
        [PqlOp.Below] = "<",
        [PqlOp.AtMost] = "<=",
        [PqlOp.Between] = "between",
        [PqlOp.Contains] = "contains",
        [PqlOp.NotContains] = "notcontains",
        [PqlOp.Like] = "like",
        [PqlOp.NotLike] = "notlike"
    };

    private static readonly IReadOnlyDictionary<PqlOp, PqlOp> Opposites = new Dictionary<PqlOp, PqlOp>
    {
        [PqlOp.Is] = PqlOp.IsNot,
        [PqlOp.IsNot] = PqlOp.Is,
        [PqlOp.In] = PqlOp.NotIn,
        [PqlOp.NotIn] = PqlOp.In,
        [PqlOp.Contains] = PqlOp.NotContains,
        [PqlOp.NotContains] = PqlOp.Contains,
        [PqlOp.Like] = PqlOp.NotLike,
        [PqlOp.NotLike] = PqlOp.Like
    };

    public static bool TakesAList(this PqlOp op)
    {
        return op is PqlOp.In or PqlOp.NotIn;
    }

    public static bool AsksForTheWhole(this PqlOp op)
    {
        return op is PqlOp.Is or PqlOp.IsNot or PqlOp.In or PqlOp.NotIn;
    }

    public static bool AsksForAPiece(this PqlOp op)
    {
        return op is PqlOp.Contains or PqlOp.NotContains or PqlOp.Like or PqlOp.NotLike;
    }

    public static bool NeedsAnOrder(this PqlOp op)
    {
        return op is PqlOp.Above or PqlOp.AtLeast or PqlOp.Below or PqlOp.AtMost or PqlOp.Between;
    }

    public static bool LeavesOut(this PqlOp op)
    {
        return op is PqlOp.IsNot or PqlOp.NotIn or PqlOp.NotContains or PqlOp.NotLike;
    }

    public static PqlOp? Opposite(this PqlOp op)
    {
        return Opposites.TryGetValue(op, out var opposite) ? opposite : null;
    }
}
