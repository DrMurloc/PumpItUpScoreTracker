using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application;

internal interface IPlayerHighlightCapturer
{
    Task Capture(ScoreHighlightsCapturedEvent e, CancellationToken cancellationToken);
}

internal sealed class PlayerHighlightCapturer : IPlayerHighlightCapturer
{
    private static readonly TimeSpan RarityCacheTtl = TimeSpan.FromHours(3);

    private readonly IBus _bus;
    private readonly IMemoryCache _cache;
    private readonly IChartRepository _charts;
    private readonly IMediator _mediator;
    private readonly IPlayerHighlightRepository _highlights;
    private readonly IPlayerStatsReader _playerStats;
    private readonly IScoreReader _scores;

    public PlayerHighlightCapturer(IChartRepository charts, IScoreReader scores,
        IPlayerHighlightRepository highlights, IPlayerStatsReader playerStats, IMemoryCache cache, IBus bus,
        IMediator mediator)
    {
        _mediator = mediator;
        _charts = charts;
        _scores = scores;
        _highlights = highlights;
        _playerStats = playerStats;
        _cache = cache;
        _bus = bus;
    }

    public async Task Capture(ScoreHighlightsCapturedEvent e, CancellationToken cancellationToken)
    {
        if (e.Changes.Count == 0 && e.Milestones.Count == 0) return;

        if (HardmodeVisibility.Carries(e) && !await HardmodeOptIn.Read(_mediator, e.UserId, cancellationToken))
            e = HardmodeVisibility.Strip(e);

        var charts = (await _charts.GetCharts(e.Mix,
                chartIds: e.Changes.Select(c => c.ChartId).Distinct(),
                cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);

        var snapshot = await GetRaritySnapshot(e.Mix, cancellationToken);
        var stats = await _playerStats.GetStats(e.Mix, e.UserId, cancellationToken);
        var wins = PlayerHighlightPolicy.Classify(e, charts, snapshot, stats);
        if (wins.Count == 0) return;

        var stored = await _highlights.Add(e.EventId, e.UserId, e.Mix, e.OccurredAt, e.SessionId, wins,
            cancellationToken);

        if (stored)
            await _bus.Publish(new PlayerHighlightsStoredEvent(e.EventId, e.UserId, e.Mix, e.OccurredAt),
                cancellationToken);
    }

    private async Task<RaritySnapshot> GetRaritySnapshot(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await _cache.GetOrCreateAsync(CacheKeys.Mix(nameof(PlayerHighlightCapturer), mix, "Rarity"), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = RarityCacheTtl;
            var pgHolders = (await _scores.GetChartScoreAggregates(mix, cancellationToken))
                .ToDictionary(a => a.ChartId, a => a.PgCount);
            var activePlayers = (await _scores.GetUsersWithRecords(mix, SeasonId.AllTime, cancellationToken)).Count;
            return new RaritySnapshot(pgHolders, activePlayers);
        }))!;
    }
}
