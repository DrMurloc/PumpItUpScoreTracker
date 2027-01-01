using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Songs;

internal static class SongOrder
{
    private static readonly ChartType[] Types =
    [
        ChartType.Single, ChartType.Double, ChartType.SinglePerformance, ChartType.DoublePerformance, ChartType.HalfDouble,
        ChartType.CoOp
    ];

    public static IEnumerable<T> InTheSongsOrder<T>(this IEnumerable<T> charts, Func<T, Chart> chartOf)
    {
        return charts.OrderBy(each => Array.IndexOf(Types, chartOf(each).Type)).ThenBy(each => (int)chartOf(each).Level);
    }

    public static Chart ReadOn(this ChartLineage chart, IReadOnlyList<MixEnum> mixesInReadingOrder)
    {
        return mixesInReadingOrder.Select(chart.In).OfType<Chart>().FirstOrDefault() ?? chart.On.InReadingOrder(on => on.Mix).First();
    }

    public static Chart ReadOn(this ChartLineage chart, MixEnum mix)
    {
        return chart.ReadOn([mix]);
    }
}
