namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PastRunRecord(string Name, DateTimeOffset BeganAt, DateTimeOffset EndedAt, bool Broke);
