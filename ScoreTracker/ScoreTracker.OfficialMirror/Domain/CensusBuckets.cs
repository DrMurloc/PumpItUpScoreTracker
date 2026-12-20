using System.Globalization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class CensusBuckets
{
    public const string All = "";
    public const string Over27 = "27over";
    public const string Over10 = "10over";
    public const string CoOp = "coop";

    public const string SubTen = "sub10";

    public static bool IsAggregate(string bucket)
    {
        return bucket is All or Over10;
    }

    public static IReadOnlyList<string> Partitioning(IEnumerable<string> offered)
    {
        return offered.Where(b => !IsAggregate(b)).Distinct(StringComparer.Ordinal).ToArray();
    }

    public static string For(ChartType type, DifficultyLevel level, IReadOnlyCollection<string> offered)
    {
        if (type == ChartType.CoOp) return CoOp;

        var numeric = offered.Where(b => int.TryParse(b, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            .Select(b => int.Parse(b, CultureInfo.InvariantCulture))
            .ToArray();
        if (numeric.Length == 0) return SubTen;

        var value = (int)level;
        if (value > numeric.Max()) return offered.Contains(Over27) ? Over27 : SubTen;
        if (value < numeric.Min()) return SubTen;
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
