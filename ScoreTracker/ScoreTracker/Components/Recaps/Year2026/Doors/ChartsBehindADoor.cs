using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Chart = ScoreTracker.SharedKernel.Models.Chart;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Doors;

public static class ChartsBehindADoor
{
    public static IReadOnlyList<(Chart Chart, int Sessions)> StillThere(this OpenedRecap recap, IEnumerable<ChartInSessions> charts)
    {
        return charts.Select(chart => (Chart: recap.ChartOn(MixEnum.Phoenix2, chart.ChartId), chart.Sessions))
            .Where(chart => chart.Chart != null).Select(chart => (chart.Chart!, chart.Sessions)).ToArray();
    }

    public static IReadOnlyList<(Chart Chart, int? Then, int? Now)> StillThere(this OpenedRecap recap, IEnumerable<ThenAndNow> charts,
        MixEnum mix = MixEnum.Phoenix2)
    {
        return charts.Select(chart => (Chart: recap.ChartOn(mix, chart.ChartId), chart.Then, chart.Now))
            .Where(chart => chart.Chart != null).Select(chart => (chart.Chart!, chart.Then, chart.Now)).ToArray();
    }
}
