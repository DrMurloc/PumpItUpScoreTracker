using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class GetLimboChartsHandler(ILimboChartRepository charts, IMemoryCache cache)
    : IRequestHandler<GetLimboChartsQuery, IReadOnlySet<Guid>>
{
    public async Task<IReadOnlySet<Guid>> Handle(GetLimboChartsQuery request,
        CancellationToken cancellationToken)
    {
        var key = LedgerCacheKeys.LimboCharts(request.Mix);
        if (cache.TryGetValue(key, out IReadOnlySet<Guid>? cached) && cached != null) return cached;

        var flagged = await charts.GetLimboCharts(request.Mix, cancellationToken);
        cache.Set(key, flagged, LedgerCacheKeys.LimboChartsTtl);
        return flagged;
    }
}
