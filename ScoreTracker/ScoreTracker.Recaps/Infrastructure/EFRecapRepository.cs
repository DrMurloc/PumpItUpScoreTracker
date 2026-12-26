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
    public int BytesOfAMorningAtOnce { get; init; } = 1_000_000;

    public async Task Save(string edition, DateTimeOffset workedOutAt, IReadOnlyCollection<Recap> recaps,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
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
        await SmallPieces.RestSince(started, cancellationToken);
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
            database.AddRange(row, new RecapMorningEntity { Edition = edition });
        }
        else if (row.WorkedOutAt > workedOutAt)
        {
            return;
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

    public async Task SaveMorning(Morning morning, CancellationToken cancellationToken)
    {
        var edition = morning.Edition.Key;
        var written = MorningOnRecord.Write(morning);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<RecapMorningEntity>().Where(m => m.Edition == edition)
            .ExecuteUpdateAsync(row => row.SetProperty(m => m.Morning, Array.Empty<byte>()), cancellationToken);
        foreach (var piece in written.Chunk(BytesOfAMorningAtOnce))
            await SmallPieces.ThenRest(() => database.Database.ExecuteSqlAsync(
                $"UPDATE scores.RecapEdition SET Morning.WRITE({piece}, NULL, 0) WHERE Edition = {edition}",
                cancellationToken), cancellationToken);
    }

    public async Task<Morning?> GetMorning(string edition, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<RecapMorningEntity>().Where(m => m.Edition == edition).Select(m => m.Morning)
            .FirstOrDefaultAsync(cancellationToken) is { } written
            ? MorningOnRecord.Read(written)
            : null;
    }

    public async Task DeleteMorning(string edition, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<RecapMorningEntity>().Where(m => m.Edition == edition && m.Morning != null)
            .ExecuteUpdateAsync(row => row.SetProperty(m => m.Morning, (byte[]?)null), cancellationToken);
    }

    public async Task Delete(string edition, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<RecapEntity>().Where(r => r.Edition == edition && r.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<KeptRecap?> Get(string edition, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var kept = await (from recap in database.Set<RecapEntity>()
            where recap.Edition == edition && recap.UserId == userId
            from shared in database.Set<RecapEditionEntity>().Where(e => e.Edition == recap.Edition).DefaultIfEmpty()
            select new { recap.Summary, recap.Deck, recap.WorkedOutAt, Shared = shared == null ? null : shared.Shared })
            .FirstOrDefaultAsync(cancellationToken);
        return kept == null
            ? null
            : new KeptRecap(RecapJson.Read<RecapSummary>(kept.Summary)!, RecapJson.Read<RecapDeck>(kept.Deck)!,
                kept.Shared == null ? new RecapShared(0) : RecapJson.Read<RecapShared>(kept.Shared)!, kept.WorkedOutAt);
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
