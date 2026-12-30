using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public static class ChartLifeEvents
{
    public static IReadOnlyList<ChartHistoryEvent> Of(Chart chart, HistoryVerdict? known)
    {
        return known?.Events is { Count: > 0 } events
            ? events
            : [new ChartHistoryEvent(chart.OriginalMix, ChartHistoryEventKind.Debuted, chart.Debut, chart.Level, 0)];
    }
}
