using ScoreTracker.ScoreLedger.Contracts;

namespace ScoreTracker.ScoreLedger.Domain;

internal interface ILedgerStatsRepository
{
    Task<LedgerCount?> GetLastCount(CancellationToken cancellationToken);
    Task<LedgerCount> Count(DateTimeOffset sinceUtc, CancellationToken cancellationToken);
    Task Keep(LedgerCount count, DateTimeOffset countedAt, CancellationToken cancellationToken);
}

internal sealed record LedgerCount(long PhoenixRecords, long LegacyAttempts, IReadOnlyList<LedgerDayVolume> Days);
