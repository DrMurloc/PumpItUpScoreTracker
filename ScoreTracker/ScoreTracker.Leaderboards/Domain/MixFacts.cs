using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Leaderboards.Domain;

internal sealed class MixFacts
{
    private const int ChartsForALevelsAverage = 5;

    private readonly double _averageShare;
    private readonly IReadOnlyDictionary<int, double> _levelShares;
    private readonly IReadOnlySet<(Guid ChartId, DateOnly Day)> _limboCharts;
    private readonly IReadOnlyDictionary<Guid, int>? _publicPasses;
    private readonly IReadOnlyDictionary<Guid, double> _shares;

    public MixFacts(MixEnum mix, IEnumerable<Chart> charts, IReadOnlyCollection<HoldTickChartStat> holdTicks,
        IEnumerable<LimboDay> limboDays, IReadOnlyDictionary<Guid, int>? publicPasses = null)
    {
        Mix = mix;
        _publicPasses = publicPasses;
        Charts = charts.ToDictionary(c => c.Id);
        _shares = holdTicks.ToDictionary(c => c.ChartId, c => c.Share);
        _levelShares = holdTicks.GroupBy(c => c.Level)
            .Where(level => level.Count() >= ChartsForALevelsAverage)
            .ToDictionary(level => level.Key, level => level.Average(c => c.Share));
        _averageShare = holdTicks.Select(c => c.Share).DefaultIfEmpty().Average();
        _limboCharts = limboDays.Select(day => (day.ChartId, PlayDay.Of(day.ForDate))).ToHashSet();
    }

    public MixEnum Mix { get; }

    public IReadOnlyDictionary<Guid, Chart> Charts { get; }

    public Chart ChartOf(Guid chartId)
    {
        return Charts[chartId];
    }

    public double HoldTickShareOf(Guid chartId)
    {
        if (_shares.TryGetValue(chartId, out var share)) return share;

        var chart = Charts[chartId];
        return chart.Type != ChartType.CoOp && _levelShares.TryGetValue(chart.Level, out var average)
            ? average
            : _averageShare;
    }

    public int PublicPassesOn(Guid chartId)
    {
        return _publicPasses?.GetValueOrDefault(chartId) ?? 0;
    }

    public bool IsOnItsLimboDay(ScoreJournalEntry play)
    {
        return _limboCharts.Contains((play.ChartId, PlayDay.Of(play.OccurredAt)));
    }
}
