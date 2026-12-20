namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record LedgerActivityStats(
    long PhoenixRecordCount,
    long LegacyAttemptCount,
    IReadOnlyList<LedgerDayVolume> DailyVolumes)
{
    public long TotalRecords => PhoenixRecordCount + LegacyAttemptCount;
}

[ExcludeFromCodeCoverage]
public sealed record LedgerDayVolume(DateOnly Day, int Count);
