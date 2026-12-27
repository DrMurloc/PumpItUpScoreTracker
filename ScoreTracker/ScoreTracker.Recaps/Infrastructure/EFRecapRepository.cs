using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Recaps.Infrastructure.Entities;

namespace ScoreTracker.Recaps.Infrastructure;

internal sealed class EFRecapRepository(IDbContextFactory<ChartAttemptDbContext> factory) : IRecapRepository
{
    internal const int PlayersAtOnce = 50;

    public async Task<IReadOnlyDictionary<Guid, KnownPlayer>> GetPlayers(string edition, CancellationToken cancellationToken)
    {
        Guid[] players;
        await using (var database = await factory.CreateDbContextAsync(cancellationToken))
        {
            players = await database.Set<RecapPartEntity>().Where(p => p.Edition == edition).Select(p => p.UserId)
                .Union(database.Set<RecapEntity>().Where(r => r.Edition == edition).Select(r => r.UserId))
                .ToArrayAsync(cancellationToken);
        }

        var everybody = new Dictionary<Guid, KnownPlayer>();
        foreach (var few in players.Chunk(PlayersAtOnce))
            foreach (var (player, known) in await SmallPieces.ThenRest(() => GetAFew(edition, few, cancellationToken), cancellationToken))
                everybody[player] = known;
        return everybody;
    }

    private async Task<IReadOnlyDictionary<Guid, KnownPlayer>> GetAFew(string edition, Guid[] players,
        CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var parts = await database.Set<RecapPartEntity>().AsNoTracking()
            .Where(p => p.Edition == edition && players.Contains(p.UserId)).ToDictionaryAsync(p => p.UserId, cancellationToken);
        var recaps = await database.Set<RecapEntity>().Where(r => r.Edition == edition && players.Contains(r.UserId))
            .Select(r => new { r.UserId, r.Summary }).ToDictionaryAsync(r => r.UserId, cancellationToken);
        return players.ToDictionary(player => player, player =>
        {
            var summary = recaps.GetValueOrDefault(player) is { } recap
                ? RecapJson.ReadWhereItStillCan<RecapSummary>(recap.Summary)
                : null;
            if (!parts.TryGetValue(player, out var kept)) return new KnownPlayer(null, summary, DateTimeOffset.MinValue, null, false);

            var part = kept.Part == null ? null : PartOnRecord.ReadWhereItStillCan(kept.Part);
            var isStillReadable = kept.Part == null || part != null;
            return new KnownPlayer(part, summary, kept.WorkedOutAt, isStillReadable ? kept.MadeBy : 0, kept.IsCompared);
        });
    }

    public async Task Save(string edition, DateTimeOffset workedOutAt, IReadOnlyCollection<WorkedOut> players,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var ids = players.Select(player => player.UserId).ToArray();
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var parts = await database.Set<RecapPartEntity>().Where(p => p.Edition == edition && ids.Contains(p.UserId))
            .Select(p => p.UserId).ToArrayAsync(cancellationToken);
        var recaps = await database.Set<RecapEntity>().Where(r => r.Edition == edition && ids.Contains(r.UserId))
            .Select(r => r.UserId).ToArrayAsync(cancellationToken);
        foreach (var player in players)
        {
            database.Entry(new RecapPartEntity
            {
                Edition = edition, UserId = player.UserId, Part = player.Part == null ? null : PartOnRecord.Write(player.Part),
                MadeBy = RulesOf2026.MadeBy, WorkedOutAt = workedOutAt, IsCompared = player.IsCompared
            }).State = parts.Contains(player.UserId) ? EntityState.Modified : EntityState.Added;

            var hasARecap = recaps.Contains(player.UserId);
            if (player.Recap is { } recap)
                database.Entry(new RecapEntity
                {
                    Edition = edition, UserId = player.UserId, Summary = RecapJson.Write(recap.Summary),
                    Deck = RecapJson.Write(recap.Deck), WorkedOutAt = workedOutAt
                }).State = hasARecap ? EntityState.Modified : EntityState.Added;
            else if (hasARecap && player.Part is { Year: null })
                database.Remove(new RecapEntity { Edition = edition, UserId = player.UserId });
        }

        await database.SaveChangesAsync(cancellationToken);
        await SmallPieces.RestSince(started, cancellationToken);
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

        row.Shared = RecapJson.Write(shared);
        row.WorkedOutAt = workedOutAt;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<RecapShared?> GetShared(string edition, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<RecapEditionEntity>().Where(e => e.Edition == edition).Select(e => e.Shared)
            .FirstOrDefaultAsync(cancellationToken) is { } shared
            ? RecapJson.Read<RecapShared>(shared)
            : null;
    }

    public async Task MarkAsBehind(Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<RecapPartEntity>().Where(p => p.UserId == userId)
            .ExecuteUpdateAsync(part => part.SetProperty(p => p.MadeBy, 0), cancellationToken);
    }

    public async Task Delete(string edition, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<RecapEntity>().Where(r => r.Edition == edition && r.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<RecapPartEntity>().Where(p => p.Edition == edition && p.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task DeleteParts(string edition, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        int deleted;
        do
        {
            deleted = await SmallPieces.ThenRest(() => database.Set<RecapPartEntity>().Where(p => p.Edition == edition)
                .Take(PlayersAtOnce).ExecuteDeleteAsync(cancellationToken), cancellationToken);
        } while (deleted == PlayersAtOnce);
    }

    public async Task<KeptRecap?> Get(string edition, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var kept = await (from recap in database.Set<RecapEntity>()
            where recap.Edition == edition && recap.UserId == userId
            from shared in database.Set<RecapEditionEntity>().Where(e => e.Edition == recap.Edition).DefaultIfEmpty()
            select new
            {
                recap.Summary, recap.Deck, recap.WorkedOutAt, Shared = shared == null ? null : shared.Shared,
                IsUpToDate = database.Set<RecapPartEntity>().Any(p =>
                    p.Edition == recap.Edition && p.UserId == recap.UserId && p.IsCompared && p.MadeBy == RulesOf2026.MadeBy)
            })
            .FirstOrDefaultAsync(cancellationToken);
        return kept == null
            ? null
            : new KeptRecap(RecapJson.Read<RecapSummary>(kept.Summary)!, RecapJson.Read<RecapDeck>(kept.Deck)!,
                kept.Shared == null ? new RecapShared(0) : RecapJson.Read<RecapShared>(kept.Shared)!, kept.WorkedOutAt,
                kept.IsUpToDate);
    }

    public async Task<IReadOnlyDictionary<Guid, RecapSummary>> GetSummaries(string edition,
        IReadOnlyCollection<Guid>? players, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var kept = database.Set<RecapEntity>().Where(r => r.Edition == edition);
        var summaries = await (players == null ? kept : kept.Where(r => players.Contains(r.UserId)))
            .Select(r => new { r.UserId, r.Summary }).ToArrayAsync(cancellationToken);
        return summaries.Select(r => (r.UserId, Summary: RecapJson.ReadWhereItStillCan<RecapSummary>(r.Summary)))
            .Where(r => r.Summary != null).ToDictionary(r => r.UserId, r => r.Summary!);
    }
}
