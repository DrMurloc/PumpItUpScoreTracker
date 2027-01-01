namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HourCountRecord(DateTimeOffset Hour, int Count);

[ExcludeFromCodeCoverage]
public sealed record LoggedErrorRecord(string Kind, string Place, string Text, IReadOnlyList<HourCountRecord> Hours);

[ExcludeFromCodeCoverage]
public sealed record RefusedRequestsRecord(IssueCause Cause, string? Call, IReadOnlyList<HourCountRecord> Hours, IReadOnlyDictionary<string, int> Countries, IReadOnlyList<string> AskedBy);
