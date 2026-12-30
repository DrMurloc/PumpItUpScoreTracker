using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Caching;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetSongLineHandler(IChartStepChartRepository stepCharts, IMemoryCache cache)
    : IRequestHandler<GetSongLineQuery, SongLineRecord?>
{
    private static readonly TimeSpan KeptAsLongAsItsSteps = TimeSpan.FromDays(14);

    public async Task<SongLineRecord?> Handle(GetSongLineQuery request, CancellationToken cancellationToken)
    {
        var banked = await stepCharts.Get(request.ChartId, cancellationToken);
        if (banked == null) return null;

        return cache.GetOrCreate(
            CacheKeys.Mix(nameof(GetSongLineHandler), request.Mix, request.ChartId, banked.UpdatedAt.UtcTicks),
            entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = KeptAsLongAsItsSteps;
                return StepChartPayloadCodec.Decode(banked.Payload) is { } steps
                       && StepChartPayloadCodec.VerdictFor(steps, request.Mix) is { Visibility: not StepChartVisibility.Excluded } verdict
                    ? SongLine.Of(steps, verdict)
                    : null;
            });
    }
}
