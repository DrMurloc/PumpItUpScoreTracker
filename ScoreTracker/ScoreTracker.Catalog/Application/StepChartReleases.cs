using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class StepChartReleases(IStepChartReleaseRepository releases, IChartStepChartRepository stepCharts, IDateTimeOffsetAccessor clock)
{
    public async Task<StepChartRelease?> NextOf(IReadOnlyList<StepChartRelease> published, CancellationToken cancellationToken)
    {
        var met = new ReleasesMet(await releases.GetAll(cancellationToken));
        if (met.NextOf(published) is not { } next) return null;
        if (!met.IsHereBy(next, NumberOf((await stepCharts.GetVintages(cancellationToken)).FirstOrDefault()))) return next;
        await releases.Finish(next.PublishedAt, next.Number, clock.Now, null, cancellationToken);
        return null;
    }

    public async Task<IReadOnlyList<string>> LostBy(int number, IReadOnlyCollection<string> charts, CancellationToken cancellationToken)
    {
        var there = charts.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (await releases.GetChartsOfTheLastLoaded(cancellationToken) is { } before) return before.Where(chart => !there.Contains(chart)).ToArray();
        if ((await stepCharts.GetVintages(cancellationToken)).FirstOrDefault(vintage => NumberOf(vintage) != number) is not { } last) return [];
        return (await stepCharts.GetKeysOf(last, PiuCenterMetrics.Source, cancellationToken)).GroupBy(each => each.ChartId, each => each.Key).Where(keys => !keys.Any(there.Contains)).Select(keys => keys.First()).ToArray();
    }

    private static int? NumberOf(string? vintage) => int.TryParse(vintage, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
