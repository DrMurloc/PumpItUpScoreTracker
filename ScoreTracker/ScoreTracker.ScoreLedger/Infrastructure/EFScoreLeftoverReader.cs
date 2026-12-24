using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFScoreLeftoverReader(IDbContextFactory<ChartAttemptDbContext> factory) : IScoreLeftoverReader
{
    private const int AccountsAtOnce = 200;

    public async Task<IReadOnlySet<Guid>> GetAccountsWithScores(IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var withScores = new HashSet<Guid>();
        foreach (var asked in userIds.Chunk(AccountsAtOnce))
            withScores.UnionWith(await OwnersAmong(database, asked).ToArrayAsync(cancellationToken));

        return withScores;
    }

    private static IQueryable<Guid> OwnersAmong(ChartAttemptDbContext database, Guid[] asked)
    {
        return database.Set<ScoreEventJournalEntity>().Where(e => asked.Contains(e.UserId)).Select(e => e.UserId)
            .Union(database.Set<PhoenixRecordStatsEntity>().Where(e => asked.Contains(e.UserId)).Select(e => e.UserId))
            .Union(database.Set<PhoenixRecordEntity>().IgnoreQueryFilters().Where(e => asked.Contains(e.UserId))
                .Select(e => e.UserId))
            .Union(database.Set<BestAttemptEntity>().Where(e => asked.Contains(e.UserId)).Select(e => e.UserId))
            .Union(database.Set<ScoreSessionEntity>().Where(e => asked.Contains(e.UserId)).Select(e => e.UserId));
    }
}
