using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.ChartIntelligence.Application;

internal sealed class PumbilityFoldersHandler
    : IRequestHandler<GetPumbilityFoldersQuery, IReadOnlyList<PumbilityFolderRecord>>
{
    private readonly TierListBlendBuilder _builder;
    private readonly IMemoryCache _cache;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ITierListRepository _tierLists;

    public PumbilityFoldersHandler(IMediator mediator, IChartRepository charts, IScoreProjector projector,
        ITierListRepository tierLists, ITitleRepository titles, IScoreReader scores,
        ICurrentUserAccessor currentUser, IMemoryCache cache)
    {
        _builder = new TierListBlendBuilder(mediator, charts, projector, tierLists, titles, scores);
        _tierLists = tierLists;
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<IReadOnlyList<PumbilityFolderRecord>> Handle(GetPumbilityFoldersQuery request,
        CancellationToken cancellationToken)
    {
        var userId = request.Personalized ? request.UserId ?? _currentUser.User.Id : (Guid?)null;
        var cacheKey = userId == null
            ? CacheKeys.Mix(nameof(PumbilityFoldersHandler), request.Mix, "community")
            : CacheKeys.Viewer(nameof(PumbilityFoldersHandler), request.Mix, SeasonId.AllTime, userId);
        if (_cache.TryGetValue<IReadOnlyList<PumbilityFolderRecord>>(cacheKey, out var cached) &&
            cached is { Count: > 0 })
            return cached;

        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            entry.SlidingExpiration = TimeSpan.FromHours(1);
            var folders = new List<PumbilityFolderRecord>();
            foreach (var chartType in PumbilityPools.TypesOn(request.Mix))
            {
                if (userId != null && request.Mix.UsesPhoenix2Pumbility())
                {
                    folders.AddRange(
                        (await _builder.ProjectedPumbilityFolders(chartType, request.Mix, userId.Value, cancellationToken))
                        .Select(level => new PumbilityFolderRecord(chartType, level)));
                    continue;
                }

                var peerKey = userId == null
                    ? PumbilityPeers.Community
                    : await _builder.ResolveViewerPeers(chartType, request.Mix, userId.Value,
                        cancellationToken);
                if (peerKey == null) continue;
                folders.AddRange(
                    (await _tierLists.GetPumbilityTierListFolders(request.Mix, peerKey, cancellationToken))
                    .Where(f => f.ChartType == chartType)
                    .Select(f => new PumbilityFolderRecord(f.ChartType, f.Level)));
            }

            if (folders.Count == 0) entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            return (IReadOnlyList<PumbilityFolderRecord>)folders;
        }) ?? Array.Empty<PumbilityFolderRecord>();
    }
}
