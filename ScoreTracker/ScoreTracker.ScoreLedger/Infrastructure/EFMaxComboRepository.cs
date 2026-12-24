using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFMaxComboRepository(IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache cache)
    : IMaxComboRepository
{
    internal const int RowsAtOnce = 2000;

    public async IAsyncEnumerable<MissingMaxCombo> GetMissing(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var record in Missing<PhoenixRecordEntity>(true, cancellationToken)) yield return record;
        await foreach (var play in Missing<ScoreEventJournalEntity>(false, cancellationToken)) yield return play;
    }

    public async Task Fill(MissingMaxCombo missing, int maxCombo, CancellationToken cancellationToken)
    {
        if (!missing.IsRecord)
        {
            await Fill<ScoreEventJournalEntity>(missing, maxCombo, cancellationToken);
            return;
        }

        await Fill<PhoenixRecordEntity>(missing, maxCombo, cancellationToken);
        cache.Remove(EFPhoenixRecordsRepository.ScoreCache(missing.UserId, missing.Mix, SeasonId.AllTime));
    }

    private async IAsyncEnumerable<MissingMaxCombo> Missing<TRow>(bool isRecord,
        [EnumeratorCancellation] CancellationToken cancellationToken) where TRow : class, IJudgedRow
    {
        Guid? readTo = Guid.Empty;
        while (readTo is { } after)
        {
            (readTo, var rows) =
                await SmallPieces.ThenRest(() => Stretch<TRow>(after, cancellationToken), cancellationToken);
            foreach (var row in rows)
            {
                var mix = MixIds.ToEnum(row.MixId);
                if (!mix.UsesLegacyScoring())
                    yield return new MissingMaxCombo(row.Id, isRecord, row.UserId, mix, row.ChartId,
                        new JudgementCounts(row.Perfects!.Value, row.Greats!.Value, row.Goods!.Value, row.Bads!.Value,
                            row.Misses!.Value), row.Score!.Value, row.IsBroken);
            }
        }
    }

    private async Task<(Guid? ReadTo, TRow[] Rows)> Stretch<TRow>(Guid after, CancellationToken cancellationToken)
        where TRow : class, IJudgedRow
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var stretch = await database.Set<TRow>().IgnoreQueryFilters()
            .Where(r => r.Id > after)
            .OrderBy(r => r.Id)
            .Select(r => new { r.Id, IsMissing = r.Perfects != null && r.Score != null && r.MaxCombo == null })
            .Take(RowsAtOnce)
            .ToArrayAsync(cancellationToken);
        var readTo = stretch.Length < RowsAtOnce ? (Guid?)null : stretch[^1].Id;
        var missing = stretch.Where(r => r.IsMissing).Select(r => r.Id).ToArray();
        return missing.Length == 0
            ? (readTo, [])
            : (readTo, await database.Set<TRow>().AsNoTracking().Where(r => missing.Contains(r.Id))
                .ToArrayAsync(cancellationToken));
    }

    private async Task Fill<TRow>(MissingMaxCombo missing, int maxCombo, CancellationToken cancellationToken)
        where TRow : class, IJudgedRow
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var score = (int)missing.Score;
        await database.Set<TRow>()
            .Where(r => r.Id == missing.Id)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.MaxCombo,
                r => r.MaxCombo == null && r.Score == score ? maxCombo : r.MaxCombo), cancellationToken);
    }
}
