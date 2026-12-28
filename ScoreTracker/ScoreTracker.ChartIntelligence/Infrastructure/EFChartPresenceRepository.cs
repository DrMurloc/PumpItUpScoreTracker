using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.ChartIntelligence.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Infrastructure;

internal sealed class EFChartPresenceRepository : IChartPresenceRepository
{
    private const char DotSeparator = ';';

    private static readonly TimeSpan ColumnsKept = TimeSpan.FromDays(1);

    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFChartPresenceRepository(IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    private static string ColumnsKey(MixEnum mix)
    {
        return CacheKeys.Mix(nameof(EFChartPresenceRepository), mix, "Columns");
    }

    public async Task Replace(MixEnum mix, ChartPresenceCensusResult census, DateTimeOffset computedAt,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await database.Set<ChartPumbilityPresenceEntity>().Where(e => e.MixId == mixId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<ChartPumbilityPresenceColumnEntity>().Where(e => e.MixId == mixId)
            .ExecuteDeleteAsync(cancellationToken);

        await database.Set<ChartPumbilityPresenceColumnEntity>().AddRangeAsync(census.Columns.Select(c =>
            new ChartPumbilityPresenceColumnEntity
            {
                MixId = mixId,
                CountsBoardPlayers = c.CountsBoardPlayers,
                ColumnOrder = c.Order,
                Band = c.Band.ToString(),
                Players = c.Players,
                SitePlayers = c.SitePlayers,
                ComputedAt = computedAt
            }), cancellationToken);
        await database.Set<ChartPumbilityPresenceEntity>().AddRangeAsync(census.Rows.Select(r =>
            new ChartPumbilityPresenceEntity
            {
                MixId = mixId,
                ChartId = r.ChartId,
                ColumnOrder = r.Column,
                CountsBoardPlayers = r.CountsBoardPlayers,
                Holders = r.Holders,
                SpotMin = r.Spots?.Min,
                SpotP25 = r.Spots?.P25,
                SpotMedian = r.Spots?.Median,
                SpotP75 = r.Spots?.P75,
                SpotMax = r.Spots?.Max,
                Dots = r.Dots.Count == 0
                    ? null
                    : string.Join(DotSeparator, r.Dots.Select(d => d.ToString(CultureInfo.InvariantCulture))),
                FolderSpots = r.FolderSpots,
                FolderP25 = r.Folder?.P25,
                FolderMedian = r.Folder?.Median,
                FolderP75 = r.Folder?.P75
            }), cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        _cache.Remove(ColumnsKey(mix));
    }

    public Task<ChartPresenceColumns> GetColumns(MixEnum mix, CancellationToken cancellationToken)
    {
        return _cache.Keep(ColumnsKey(mix), ColumnsKept, () => ReadColumns(mix), cancellationToken);
    }

    private async Task<ChartPresenceColumns> ReadColumns(MixEnum mix)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync();
        var rows = await database.Set<ChartPumbilityPresenceColumnEntity>()
            .Where(e => e.MixId == mixId)
            .OrderByDescending(e => e.CountsBoardPlayers).ThenBy(e => e.ColumnOrder)
            .ToArrayAsync();
        return new ChartPresenceColumns(
            rows.Select(e => new ChartPresenceColumnRow(e.CountsBoardPlayers, e.ColumnOrder, Name.From(e.Band),
                    e.Players, e.SitePlayers))
                .ToArray(),
            rows.Length == 0 ? null : rows[0].ComputedAt);
    }

    public async Task<IReadOnlyList<ChartPresenceRow>> GetRows(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.Set<ChartPumbilityPresenceEntity>()
            .Where(e => e.MixId == mixId && e.ChartId == chartId)
            .OrderBy(e => e.ColumnOrder)
            .ToArrayAsync(cancellationToken);
        return rows.Select(e => new ChartPresenceRow(e.ChartId, e.ColumnOrder, e.CountsBoardPlayers, e.Holders,
                e.SpotMin is { } min && e.SpotP25 is { } p25 && e.SpotMedian is { } median && e.SpotP75 is { } p75 &&
                e.SpotMax is { } max
                    ? new PumbilitySpots(min, p25, median, p75, max)
                    : null,
                e.Dots == null
                    ? Array.Empty<double>()
                    : e.Dots.Split(DotSeparator).Select(d => double.Parse(d, CultureInfo.InvariantCulture)).ToArray(),
                e.FolderSpots,
                e.FolderP25 is { } folderP25 && e.FolderMedian is { } folderMedian && e.FolderP75 is { } folderP75
                    ? new PumbilitySpotBox(folderP25, folderMedian, folderP75)
                    : null))
            .ToArray();
    }
}
