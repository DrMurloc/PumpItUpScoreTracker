namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RunDaysRecord(DateOnly? WrittenSince, IReadOnlyList<RunDayRecord> Days);

[ExcludeFromCodeCoverage]
public sealed record RunDayRecord(string Name, DateOnly Day, int Broke);
