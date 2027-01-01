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
    DoublePerformance,
    Easy,
    Normal,
    Hard,
    Crazy,
    Freestyle,
    Nightmare,
    Practice,
    Another,
    AnotherNormal,
    AnotherHard,
    AnotherCrazy,
    AnotherFreestyle,
    AnotherNightmare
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
    private static readonly IReadOnlyDictionary<PqlSide, LegacySlot> OldNames =
        Enum.GetValues<LegacySlot>().ToDictionary(name => Enum.Parse<PqlSide>(name.ToString()));

    private static readonly IReadOnlyDictionary<LegacySlot, PqlSide> ByOldName =
        OldNames.ToDictionary(side => side.Value, side => side.Key);

    public static LegacySlot? OldName(this PqlSide side)
    {
        return OldNames.TryGetValue(side, out var name) ? name : null;
    }

    public static PqlSide Of(LegacySlot name)
    {
        return ByOldName[name];
    }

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
            _ => side.OldName()?.ToString() ?? ""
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

    public static bool CanStandAlone(this PqlSide side)
    {
        return side.IsAFolder() || side.OldName() != null;
    }

    public static ChartTypeCategory? OfTheMap(this PqlSide side)
    {
        return side switch
        {
            PqlSide.Single or PqlSide.SinglePerformance => ChartTypeCategory.Single,
            PqlSide.Double or PqlSide.HalfDouble or PqlSide.DoublePerformance => ChartTypeCategory.Double,
            PqlSide.CoOp => ChartTypeCategory.CoOp,
            _ => null
        };
    }

    public static PqlSide Of(ChartTypeCategory side)
    {
        return side switch
        {
            ChartTypeCategory.Single => PqlSide.Single,
            ChartTypeCategory.Double => PqlSide.Double,
            _ => PqlSide.CoOp
        };
    }

    public static bool IsOn(this PqlSide side, ChartTypeCategory other)
    {
        return side.OfTheMap() is { } mine
            ? mine == other
            : side == PqlSide.Either && other != ChartTypeCategory.CoOp;
    }

    public static bool Finds(this PqlSide side, PqlSide other)
    {
        return side.OldName() != null ? side == other : other.OfTheMap() is { } there && side.IsOn(there);
    }

    public static PqlSide Named(string word)
    {
        var letters = word.ToLowerInvariant().Replace("-", "").Replace(" ", "");
        if (LegacySlotHelperMethods.TryParseLegacySlot(letters, out var name)) return Of(name);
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
