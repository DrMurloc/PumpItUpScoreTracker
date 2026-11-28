using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Application;

internal sealed class PersonalizedBreakdownHandler
    : IRequestHandler<GetPersonalizedTierListBreakdownQuery, PersonalizedTierListBreakdown>
{
    private static readonly string[] PersonalizingLenses = { "Score" };

    private readonly TierListBlendBuilder _builder;
    private readonly IMemoryCache _cache;
    private readonly ICurrentUserAccessor _currentUser;

    public PersonalizedBreakdownHandler(IMediator mediator, IChartRepository charts,
        ICurrentUserAccessor currentUser, IMemoryCache cache, IScoreProjector projector,
        ITierListRepository tierLists, ITitleRepository titles, IScoreReader scores)
    {
        _builder = new TierListBlendBuilder(mediator, charts, projector, tierLists, titles, scores);
        _currentUser = currentUser;
        _cache = cache;
    }

    public async Task<PersonalizedTierListBreakdown> Handle(GetPersonalizedTierListBreakdownQuery request,
        CancellationToken cancellationToken)
    {
        var lens = request.Lens.ToString();
        if (!PersonalizingLenses.Contains(lens, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentOutOfRangeException(nameof(request.Lens), lens,
                "Only the Score lens personalizes");

        var userId = request.UserId ?? _currentUser.User.Id;
        var cacheKey = CacheKeys.Viewer(nameof(PersonalizedBreakdownHandler), request.Mix, SeasonId.AllTime, lens, request.ChartType,
            request.Level, userId);
        return await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6);
            entry.SlidingExpiration = TimeSpan.FromHours(1);
            return await Build(request, lens, userId, cancellationToken);
        }) ?? throw new InvalidOperationException("Personalized breakdown could not be built");
    }

    private async Task<PersonalizedTierListBreakdown> Build(GetPersonalizedTierListBreakdownQuery request,
        string lens, Guid userId, CancellationToken cancellationToken)
    {
        var computation = await _builder.Compute(request.ChartType, request.Level, lens, userId, request.Mix,
            cancellationToken);
        var community = await _builder.Compute(request.ChartType, request.Level, lens, null, request.Mix,
            cancellationToken);

        var charts = computation.FolderCharts
            .Select(c => new BreakdownChartRecord(
                c.Id,
                TierListBlendBuilder.Combine("Community", c.Id, community.Sources, community.Modifiers)
                    .Category,
                TierListBlendBuilder.Combine("Final", c.Id, computation.Sources, computation.Modifiers)
                    .Category,
                CategoryFor(computation.Projection?.Entries, c.Id),
                computation.Projection != null && computation.Projection.Scores.TryGetValue(c.Id, out var projected)
                    ? projected
                    : null))
            .ToArray();

        return new PersonalizedTierListBreakdown(
            charts,
            TierListBlendBuilder.CommunityWeightIn(computation.Modifiers),
            computation.Modifiers.GetValueOrDefault("Projection"),
            computation.Projection?.ProjectedChartCount ?? 0,
            computation.Projection?.FolderChartCount ?? computation.FolderCharts.Count,
            computation.Projection?.PeerCount ?? 0,
            computation.Projection?.CompetitiveLevel ?? 0,
            TierListBlendBuilder.ProjectionCompetitiveWindow,
            computation.Projection?.MeanFreshness ?? 0,
            computation.IsProvisionalFallback,
            computation.Projection?.Peers);
    }

    private static TierListCategory CategoryFor(IReadOnlyDictionary<Guid, SongTierListEntry>? entries,
        Guid chartId)
    {
        return entries != null && entries.TryGetValue(chartId, out var entry)
            ? entry.Category
            : TierListCategory.Unrecorded;
    }
}
