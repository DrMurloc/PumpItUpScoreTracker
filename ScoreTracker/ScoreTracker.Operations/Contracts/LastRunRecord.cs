namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record LastRunRecord(RunRecord Run, int BrokeInARow, DateTimeOffset? LastBrokeAt, bool IsHidden);
