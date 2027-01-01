using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetMostPlayedChartHandler(IChartRepository charts, ChartFactReader facts, IMemoryCache cache)
    : IRequestHandler<GetMostPlayedChartQuery, MostPlayedChart?>
{
    public async Task<MostPlayedChart?> Handle(GetMostPlayedChartQuery request, CancellationToken cancellationToken)
    {
        var key = CacheKeys.Mix("MostPlayedChart", request.Mix, string.Join(',', request.ChartIds.Order()));
        if (cache.TryGetValue(key, out (Guid Chart, MixEnum Mix, int Players)? kept)) return await Found(kept, cancellationToken);

        kept = await Count(request, cancellationToken);
        cache.Set(key, kept, facts.UntilNextRecount());
        return await Found(kept, cancellationToken);
    }

    private async Task<(Guid, MixEnum, int)?> Count(GetMostPlayedChartQuery request, CancellationToken cancellationToken)
    {
        foreach (var mix in new[] { request.Mix, ChartHome.DefaultMix }.Distinct().Where(mix => !mix.UsesLegacyScoring()))
        {
            var onMix = (await charts.GetCatalog(cancellationToken)).In(mix);
            var there = request.ChartIds.Where(chart => onMix.GetValueOrDefault(chart) is { IsGhost: false }).ToArray();
            if (there.Length == 0) continue;
            var counts = await facts.CountScores(mix, there, cancellationToken);
            if (counts.Values.MaxBy(count => count.Count) is { Count: > 0 } most) return (most.ChartId, mix, most.Count);
        }

        return null;
    }

    private async Task<MostPlayedChart?> Found((Guid Chart, MixEnum Mix, int Players)? most, CancellationToken cancellationToken)
    {
        return most is { } found && (await charts.GetCatalog(cancellationToken)).In(found.Mix).TryGetValue(found.Chart, out var chart)
            ? new MostPlayedChart(chart, found.Players)
            : null;
    }
}
