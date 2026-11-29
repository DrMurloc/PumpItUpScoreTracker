using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScoreTracker.Data.Persistence;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Infrastructure;

internal sealed class EFHardmodeRatingRepository : IHardmodeRatingRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly ILogger<EFHardmodeRatingRepository> _logger;

    public EFHardmodeRatingRepository(IDbContextFactory<ChartAttemptDbContext> factory,
        ILogger<EFHardmodeRatingRepository> logger)
    {
        _factory = factory;
        _logger = logger;
    }

    public async Task Save(MixEnum mix, IReadOnlyCollection<HardmodeRatingRow> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return;
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        var byUser = rows.ToDictionary(r => r.UserId);
        var existing = await database.Set<PlayerStatsEntity>()
            .Where(e => e.MixId == mixId && byUser.Keys.Contains(e.UserId))
            .ToArrayAsync(cancellationToken);
        if (existing.Length != rows.Count)
            _logger.LogWarning(
                "Hardmode ratings for {Mix}: {Missing} of {Total} accounts have no PlayerStats row " +
                "and were not written",
                mix, rows.Count - existing.Length, rows.Count);

        foreach (var entity in existing)
        {
            var row = byUser[entity.UserId];
            entity.HardmodeRating = row.Combined;
            entity.HardmodeSinglesRating = row.Singles;
            entity.HardmodeDoublesRating = row.Doubles;
            entity.HardmodeChartsHeld = row.Held;
            entity.HardmodeSinglesChartsHeld = row.SinglesHeld;
            entity.HardmodeDoublesChartsHeld = row.DoublesHeld;
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task Clear(MixEnum mix, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        await database.Set<PlayerStatsEntity>()
            .Where(e => e.MixId == mixId && (e.HardmodeRating > 0 || e.HardmodeChartsHeld > 0
                                             || e.HardmodeSinglesRating > 0
                                             || e.HardmodeDoublesRating > 0
                                             || e.HardmodeSinglesChartsHeld > 0
                                             || e.HardmodeDoublesChartsHeld > 0))
            .ExecuteUpdateAsync(e => e
                .SetProperty(x => x.HardmodeRating, 0d)
                .SetProperty(x => x.HardmodeSinglesRating, 0d)
                .SetProperty(x => x.HardmodeDoublesRating, 0d)
                .SetProperty(x => x.HardmodeChartsHeld, 0)
                .SetProperty(x => x.HardmodeSinglesChartsHeld, 0)
                .SetProperty(x => x.HardmodeDoublesChartsHeld, 0), cancellationToken);
    }

    public async Task<HardmodeBoardRecord> GetBoard(MixEnum mix, ChartType? pool, Guid? viewerId,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var viewer = viewerId ?? Guid.Empty;

        var rows = await VisibleTo(database, mix, viewer)
            .Select(e => new
            {
                e.UserId,
                Hardmode = pool == ChartType.Single ? e.HardmodeSinglesRating
                    : pool == ChartType.Double ? e.HardmodeDoublesRating
                    : e.HardmodeRating,
                Held = pool == ChartType.Single ? e.HardmodeSinglesChartsHeld
                    : pool == ChartType.Double ? e.HardmodeDoublesChartsHeld
                    : e.HardmodeChartsHeld
            })
            .Where(e => e.Hardmode > 0)
            .OrderByDescending(e => e.Hardmode)
            .ToArrayAsync(cancellationToken);

        return new HardmodeBoardRecord(
            rows.Select((r, i) => new HardmodeBoardRow(i + 1, r.UserId, r.Hardmode, r.Held)).ToArray());
    }

    private static IQueryable<PlayerStatsEntity> VisibleTo(ChartAttemptDbContext database, MixEnum mix,
        Guid viewer)
    {
        var mixId = MixIds.For(mix);
        return from stats in database.Set<PlayerStatsEntity>()
            join user in database.User on stats.UserId equals user.Id
            where stats.MixId == mixId && (user.IsPublic || stats.UserId == viewer)
            select stats;
    }

    public async Task<(int Place, int Field)?> GetStanding(MixEnum mix, ChartType? pool, Guid userId,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rated = VisibleTo(database, mix, userId)
            .Select(e => new
            {
                e.UserId,
                Hardmode = pool == ChartType.Single ? e.HardmodeSinglesRating
                    : pool == ChartType.Double ? e.HardmodeDoublesRating
                    : e.HardmodeRating
            })
            .Where(e => e.Hardmode > 0);

        var mine = await rated.Where(e => e.UserId == userId).Select(e => (double?)e.Hardmode)
            .FirstOrDefaultAsync(cancellationToken);
        if (mine == null) return null;

        var above = await rated.CountAsync(e => e.Hardmode > mine, cancellationToken);
        var field = await rated.CountAsync(cancellationToken);
        return (above + 1, field);
    }

    public async Task<HardmodeRatingRow?> Get(MixEnum mix, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        return await database.Set<PlayerStatsEntity>()
            .Where(e => e.MixId == mixId && e.UserId == userId)
            .Select(e => new HardmodeRatingRow(e.UserId, e.HardmodeRating, e.HardmodeSinglesRating,
                e.HardmodeDoublesRating, e.HardmodeChartsHeld, e.HardmodeSinglesChartsHeld,
                e.HardmodeDoublesChartsHeld))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
