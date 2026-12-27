using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFPlayedSessionReader(IDbContextFactory<ChartAttemptDbContext> factory) : IPlayedSessionReader
{
    public async Task<IReadOnlyList<PlayedSession>> GetSessionsSince(MixEnum mix, DateTimeOffset since,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var plays = database.Set<ScoreEventJournalEntity>();
        var withAPlay = database.Set<ScoreSessionEntity>()
            .Where(s => s.MixId == mixId && (s.ScoreCount > 0 || plays.Any(p => p.SessionId == s.Id)));
        var stored = await withAPlay.Where(s => s.LastActivityAt >= since)
            .Select(s => new
            {
                s.Id, s.UserId, s.StartedAt, s.LastActivityAt, s.NewCount, s.UpscoreCount,
                FirstStartedAt = withAPlay.Where(e => e.UserId == s.UserId).Min(e => e.StartedAt)
            })
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        return stored.Values.GroupBy(s => new { s.UserId, s.FirstStartedAt })
            .SelectMany(player => SessionFold.Fold(player.Select(s => new StoredSessionKey(s.Id, null, mix,
                    s.StartedAt, s.LastActivityAt, new ImportWindow(s.StartedAt, s.LastActivityAt))))
                .Select(session => new PlayedSession(player.Key.UserId, session.SessionIds, session.End,
                    session.SessionIds.Sum(id => stored[id].NewCount),
                    session.SessionIds.Sum(id => stored[id].UpscoreCount),
                    session.Start == player.Key.FirstStartedAt)))
            .ToArray();
    }
}
