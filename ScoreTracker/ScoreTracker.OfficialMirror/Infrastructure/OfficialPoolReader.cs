using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class OfficialPoolReader : IOfficialPoolReader, IOfficialPoolSource
{
    private const int PoolSize = 50;

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly IOfficialSnapshotRepository _snapshots;

    public OfficialPoolReader(IOfficialSnapshotRepository snapshots,
        IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _snapshots = snapshots;
        _factory = factory;
    }

    public async Task<IReadOnlyList<OfficialPoolSlots>> GetFullPools(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var priced = await GetPricedPools(mix, cancellationToken);
        var pools = new List<OfficialPoolSlots>();
        foreach (var player in priced)
        {
            Add(player.OfficialPlayerId, null, player.Charts);
            Add(player.OfficialPlayerId, ChartType.Single,
                player.Charts.Where(c => c.ChartType == ChartType.Single));
            Add(player.OfficialPlayerId, ChartType.Double,
                player.Charts.Where(c => c.ChartType == ChartType.Double));
        }

        return pools;

        void Add(int playerId, ChartType? pool, IEnumerable<OfficialPricedChart> charts)
        {
            var fifty = charts.Take(PoolSize).ToArray();
            if (fifty.Length < PoolSize) return;
            pools.Add(new OfficialPoolSlots(playerId, pool, fifty.Select(f => f.ChartId).ToArray()));
        }
    }

    public async Task<IReadOnlyList<OfficialPricedPool>> GetPricedPools(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var latest = await _snapshots.GetLatestSealed(mix, cancellationToken);
        if (latest == null) return Array.Empty<OfficialPricedPool>();

        var scores = await _snapshots.GetChartBoardScoresIn(mix, latest.Id, PlacementScope.OfficialOnly,
            cancellationToken);
        if (scores.Count == 0) return Array.Empty<OfficialPricedPool>();

        var linked = await LinkedPlayerIds(mix, cancellationToken);
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var byPlayer = new Dictionary<int, List<OfficialPricedChart>>();
        foreach (var row in scores)
        {
            if (linked.Contains(row.PlayerId)) continue;
            if (BoardRowPricing.TypeOf(row.ChartType) is not { } chartType) continue;
            if (chartType is not (ChartType.Single or ChartType.Double)) continue;
            var value = BoardRowPricing.Price(scoring, chartType, row.Level, (int)row.Score);
            if (value <= 0) continue;
            (byPlayer.TryGetValue(row.PlayerId, out var list) ? list : byPlayer[row.PlayerId] = new())
                .Add(new OfficialPricedChart(row.ChartId, chartType, value));
        }

        return byPlayer.Select(kv => new OfficialPricedPool(kv.Key,
                kv.Value.OrderByDescending(c => c.Value).ThenBy(c => c.ChartId).ToArray()))
            .ToArray();
    }

    private async Task<IReadOnlySet<int>> LinkedPlayerIds(MixEnum mix, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        var ids = await database.Set<OfficialPlayerEntity>()
            .Where(p => p.MixId == mixId && p.UserId != null)
            .Select(p => p.Id)
            .ToArrayAsync(cancellationToken);
        return ids.ToHashSet();
    }
}
