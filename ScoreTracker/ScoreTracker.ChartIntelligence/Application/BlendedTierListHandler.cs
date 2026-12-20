using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Application;

internal sealed class BlendedTierListHandler : IRequestHandler<GetBlendedTierListQuery, TierListResult>
{
    private readonly TierListBlendBuilder _builder;
    private readonly IMemoryCache _cache;
    private readonly ICurrentUserAccessor _currentUser;

    public BlendedTierListHandler(IMediator mediator, IChartRepository charts,
        ICurrentUserAccessor currentUser, IMemoryCache cache, IScoreProjector projector,
        ITierListRepository tierLists, ITitleRepository titles, IScoreReader scores)
    {
        _builder = new TierListBlendBuilder(mediator, charts, projector, tierLists, titles, scores);
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<TierListResult> Handle(GetBlendedTierListQuery request, CancellationToken cancellationToken)
    {
        var lens = request.Lens.ToString();
        if (!TierListBlendBuilder.IsKnownLens(lens))
            throw new ArgumentOutOfRangeException(nameof(request.Lens), lens, "Unknown tier list lens");

        var userId = request.Personalized ? request.UserId ?? _currentUser.User.Id : (Guid?)null;
        var cacheKey = userId == null
            ? CacheKeys.Mix(nameof(BlendedTierListHandler), request.Mix, lens, request.ChartType, request.Level,
                "community")
            : CacheKeys.Viewer(nameof(BlendedTierListHandler), request.Mix, SeasonId.AllTime, lens, request.ChartType, request.Level,
                userId);
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            entry.SlidingExpiration = TimeSpan.FromHours(1);
            var computation = await _builder.Compute(request.ChartType, request.Level, lens, userId,
                request.Mix, cancellationToken);
            if (computation.Pumbility is { Entries.Count: 0 })
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            var entries = computation.FolderCharts
                .Select(c => TierListBlendBuilder.Combine("Final", c.Id, computation.Sources,
                    computation.Modifiers))
                .ToList();
            return new TierListResult(entries, computation.IsProvisionalFallback,
                computation.Projection?.PeerCount ?? computation.Pumbility?.PeerCount ?? 0,
                computation.Pumbility?.Appearances);
        }) ?? throw new InvalidOperationException("Blended tier list could not be built");
    }
}
