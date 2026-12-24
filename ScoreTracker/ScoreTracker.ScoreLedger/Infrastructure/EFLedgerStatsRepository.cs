using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFLedgerStatsRepository(IMemoryCache cache, IDbContextFactory<ChartAttemptDbContext> factory)
    : ILedgerStatsRepository
{
    private const int Slices = 128;
    private const string CacheKey = $"{nameof(EFLedgerStatsRepository)}_LastCount";
    private static readonly TimeSpan CacheFor = TimeSpan.FromHours(6);

    public async Task<LedgerCount?> GetLastCount(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out LedgerCount? held)) return held;

        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var last = await database.Set<LedgerCountEntity>().AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return last == null
            ? null
            : cache.Set(CacheKey, new LedgerCount(last.PhoenixRecords, last.LegacyAttempts,
                JsonSerializer.Deserialize<LedgerDayVolume[]>(last.Days)!), CacheFor);
    }

    public async Task<LedgerCount> Count(DateTimeOffset sinceUtc, CancellationToken cancellationToken)
    {
        var records = 0L;
        var days = new SortedDictionary<DateOnly, int>();
        for (var slice = 0; slice < Slices; slice++)
        {
            var part = slice;
            records += await SmallPieces.ThenRest(() => CountRecords(part, cancellationToken), cancellationToken);
            foreach (var day in await SmallPieces.ThenRest(() => CountPlays(part, sinceUtc, cancellationToken),
                         cancellationToken))
                days[day.Day] = days.GetValueOrDefault(day.Day) + day.Count;
        }

        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return new LedgerCount(records, await database.Set<BestAttemptEntity>().LongCountAsync(cancellationToken),
            days.Select(d => new LedgerDayVolume(d.Key, d.Value)).ToArray());
    }

    public async Task Keep(LedgerCount count, DateTimeOffset countedAt, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var kept = await database.Set<LedgerCountEntity>().SingleOrDefaultAsync(cancellationToken);
        if (kept == null) database.Add(kept = new LedgerCountEntity());

        kept.PhoenixRecords = count.PhoenixRecords;
        kept.LegacyAttempts = count.LegacyAttempts;
        kept.Days = JsonSerializer.Serialize(count.Days);
        kept.CountedAt = countedAt;
        await database.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey);
    }

    private async Task<long> CountRecords(int slice, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await Slice<PhoenixRecordEntity>(database, slice).LongCountAsync(cancellationToken);
    }

    private async Task<LedgerDayVolume[]> CountPlays(int slice, DateTimeOffset sinceUtc,
        CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var days = await Slice<ScoreEventJournalEntity>(database, slice)
            .Where(e => e.OccurredAt >= sinceUtc)
            .GroupBy(e => e.OccurredAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToArrayAsync(cancellationToken);
        return days.Select(d => new LedgerDayVolume(DateOnly.FromDateTime(d.Day), d.Count)).ToArray();
    }

    private static IQueryable<TRow> Slice<TRow>(ChartAttemptDbContext database, int slice)
        where TRow : class, IJudgedRow
    {
        var from = StartOf(slice);
        var rows = database.Set<TRow>().Where(r => r.UserId >= from);
        if (slice == Slices - 1) return rows;

        var until = StartOf(slice + 1);
        return rows.Where(r => r.UserId < until);
    }

    private static Guid StartOf(int slice) => new($"00000000-0000-0000-0000-{slice * 256 / Slices:x2}0000000000");
}
