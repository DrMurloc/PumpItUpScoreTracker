using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFScoreLeftoverReader(IDbContextFactory<ChartAttemptDbContext> factory) : IScoreLeftoverReader
{
    public async Task<bool> HasScores(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>().Where(e => e.UserId == userId).Select(e => e.UserId)
            .Concat(database.Set<PhoenixRecordStatsEntity>().Where(e => e.UserId == userId).Select(e => e.UserId))
            .Concat(database.Set<PhoenixRecordEntity>().IgnoreQueryFilters().Where(e => e.UserId == userId)
                .Select(e => e.UserId))
            .Concat(database.Set<BestAttemptEntity>().Where(e => e.UserId == userId).Select(e => e.UserId))
            .Concat(database.Set<ScoreSessionEntity>().Where(e => e.UserId == userId).Select(e => e.UserId))
            .AnyAsync(cancellationToken);
    }
}
