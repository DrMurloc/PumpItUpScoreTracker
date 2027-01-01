namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PutAwayRecord(string Key, DateTimeOffset At, double Amount);
