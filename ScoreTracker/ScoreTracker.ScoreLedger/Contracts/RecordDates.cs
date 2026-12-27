namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RecordDates(DateTimeOffset Oldest, DateTimeOffset Newest);
