using ScoreTracker.ScoreLedger.Contracts;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface ILedgerStatsRepository
{
    Task<LedgerTotals> GetTotals(CancellationToken cancellationToken);

    Task<IReadOnlyList<LedgerDayVolume>> GetDailyVolumes(DateTimeOffset sinceUtc,
        CancellationToken cancellationToken);
}

internal sealed record LedgerTotals(long PhoenixRecords, long LegacyAttempts);
