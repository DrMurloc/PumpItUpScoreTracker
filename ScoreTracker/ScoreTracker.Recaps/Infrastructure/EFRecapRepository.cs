using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Infrastructure.Entities;

namespace ScoreTracker.Recaps.Infrastructure;

internal sealed class EFRecapRepository(IDbContextFactory<ChartAttemptDbContext> factory) : IRecapRepository
{
    public async Task Save(string edition, DateTimeOffset workedOutAt, IReadOnlyCollection<Recap> recaps,
        CancellationToken cancellationToken)
    {
        var players = recaps.Select(r => r.UserId).ToArray();
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var kept = await database.Set<RecapEntity>()
            .Where(r => r.Edition == edition && players.Contains(r.UserId))
            .Select(r => new { r.UserId, r.WorkedOutAt })
            .ToDictionaryAsync(r => r.UserId, r => r.WorkedOutAt, cancellationToken);
        foreach (var recap in recaps)
        {
            var isKept = kept.TryGetValue(recap.UserId, out var keptAt);
            if (isKept && keptAt > workedOutAt) continue;

            var row = new RecapEntity
            {
                Edition = edition, UserId = recap.UserId, Summary = RecapJson.Write(recap.Summary),
                Deck = RecapJson.Write(recap.Deck), WorkedOutAt = workedOutAt
            };
            if (isKept) database.Update(row);
            else database.Add(row);
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAllBut(string edition, DateTimeOffset workedOutAt, IReadOnlySet<Guid> players,
        CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var older = database.Set<RecapEntity>().Where(r => r.Edition == edition && r.WorkedOutAt <= workedOutAt);
        var gone = (await older.Select(r => r.UserId).ToArrayAsync(cancellationToken))
            .Where(id => !players.Contains(id)).ToArray();
        if (gone.Length == 0) return;

        await older.Where(r => gone.Contains(r.UserId)).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task SaveShared(string edition, DateTimeOffset workedOutAt, RecapShared shared,
        CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var row = await database.Set<RecapEditionEntity>()
            .FirstOrDefaultAsync(e => e.Edition == edition, cancellationToken);
        if (row == null)
        {
            row = new RecapEditionEntity { Edition = edition };
            database.Add(row);
        }
        else if (row.WorkedOutAt > workedOutAt)
        {
            return;
        }

        row.Shared = RecapJson.Write(shared);
        row.WorkedOutAt = workedOutAt;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(string edition, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<RecapEntity>().Where(r => r.Edition == edition && r.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<KeptDeck?> GetDeck(string edition, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var kept = await database.Set<RecapEntity>().Where(r => r.Edition == edition && r.UserId == userId)
            .Select(r => new { r.Deck, r.WorkedOutAt }).FirstOrDefaultAsync(cancellationToken);
        return kept == null ? null : new KeptDeck(RecapJson.Read<RecapDeck>(kept.Deck)!, kept.WorkedOutAt);
    }
}
