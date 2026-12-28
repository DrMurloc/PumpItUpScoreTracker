using System.Globalization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal enum PqlSide
{
    Either,
    Single,
    Double,
    CoOp,
    HalfDouble,
    SinglePerformance,
    DoublePerformance
}

internal readonly record struct PqlLevel(PqlSide Side, int? Number)
{
    public const int Lowest = 1;
    public const int Highest = 29;
    public const int FewestPlayers = 2;
    public const int MostPlayers = 5;

    public bool IsWholeSide => Number == null;

    public bool Exists => IsWholeSide || (Side == PqlSide.CoOp
        ? Number is >= FewestPlayers and <= MostPlayers
        : Number is >= Lowest and <= Highest);

    public override string ToString()
    {
        return PqlSides.Letters(Side) + Number?.ToString(CultureInfo.InvariantCulture);
    }
}

internal static class PqlSides
{
    public static string Letters(PqlSide side)
    {
        return side switch
        {
            PqlSide.Single => "S",
            PqlSide.Double => "D",
            PqlSide.CoOp => "CoOp",
            PqlSide.HalfDouble => "HD",
            PqlSide.SinglePerformance => "SP",
            PqlSide.DoublePerformance => "DP",
            _ => ""
        };
    }

    public static ChartType? OneType(this PqlSide side)
    {
        return side switch
        {
            PqlSide.HalfDouble => ChartType.HalfDouble,
            PqlSide.SinglePerformance => ChartType.SinglePerformance,
            PqlSide.DoublePerformance => ChartType.DoublePerformance,
            _ => null
        };
    }

    public static bool IsAFolder(this PqlSide side)
    {
        return side is PqlSide.Single or PqlSide.Double or PqlSide.CoOp;
    }

    public static bool Holds(this PqlSide side, ChartType type)
    {
        if (side.OneType() is { } only) return type == only;
        return side switch
        {
            PqlSide.Single => type.Category() == ChartTypeCategory.Single,
            PqlSide.Double => type.Category() == ChartTypeCategory.Double,
            PqlSide.CoOp => type.Category() == ChartTypeCategory.CoOp,
            _ => type.Category() != ChartTypeCategory.CoOp
        };
    }

    public static PqlSide Named(string word)
    {
        var letters = word.ToLowerInvariant().Replace("-", "").Replace(" ", "");
        if (letters.StartsWith("half", StringComparison.Ordinal) || letters.StartsWith("hd", StringComparison.Ordinal))
            return PqlSide.HalfDouble;
        if (letters.StartsWith("singlep", StringComparison.Ordinal) || letters.StartsWith("sp", StringComparison.Ordinal))
            return PqlSide.SinglePerformance;
        if (letters.StartsWith("doublep", StringComparison.Ordinal) || letters.StartsWith("dp", StringComparison.Ordinal))
            return PqlSide.DoublePerformance;
        return letters[0] switch
        {
            's' => PqlSide.Single,
            'd' => PqlSide.Double,
            _ => PqlSide.CoOp
        };
    }
}
