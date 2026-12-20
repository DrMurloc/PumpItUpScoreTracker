using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class BoardPoolCheck
{
    public const double Tolerance = 270;

    private const int PoolSize = 50;

    public static double Rebuild(ChartType chartType, IEnumerable<(int Level, int Score)> rows)
    {
        return Rebuild(rows.Select(r => (chartType, r.Level, r.Score)));
    }

    public static double Rebuild(IEnumerable<(ChartType Type, int Level, int Score)> rows)
    {
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        return rows
            .Select(r => BoardRowPricing.Price(scoring, r.Type, r.Level, r.Score))
            .Where(v => v > 0)
            .OrderByDescending(v => v)
            .Take(PoolSize)
            .Sum();
    }

    public static bool Confirms(double rebuilt, double publishedPool)
    {
        return publishedPool - rebuilt <= Tolerance;
    }
}
