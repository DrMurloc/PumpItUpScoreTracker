namespace ScoreTracker.Translations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record TranslationPipelineStatusRecord(
    bool ClientConfigured,
    int PendingCount,
    int InFlightCount,
    int PivotedCount,
    int TranslatedCount,
    int FailedCount,
    DateTimeOffset? OldestPendingAt,
    decimal RollingSpendUsd,
    decimal InFlightEstimateUsd,
    decimal CeilingUsd,
    int NightlyCount,
    DateTimeOffset? LastSubmittedAt,
    DateTimeOffset? LastCollectedAt,
    IReadOnlyList<TranslationFailureRecord> RecentFailures);

[ExcludeFromCodeCoverage]
public sealed record TranslationFailureRecord(string SourceKey, string Reason, DateTimeOffset At);

[ExcludeFromCodeCoverage]
public sealed record RetranslationEstimateRecord(int TranslatedCount, decimal EstimatedUsd);

[ExcludeFromCodeCoverage]
public sealed record TranslationSummaryRecord(int Waiting, int Failed, decimal Last30DaysUsd, decimal CeilingUsd, DateTimeOffset? LastSentAt);
