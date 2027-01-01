namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RunErrorRecord(DateTimeOffset At, string Step, TimeSpan After, string Kind, string Message, string Where, bool WentOn);
