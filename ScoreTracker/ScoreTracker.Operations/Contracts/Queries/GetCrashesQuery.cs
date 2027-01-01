namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCrashesQuery(DateTimeOffset Since, string? Name = null) : IQuery<IReadOnlyList<RunRecord>>;
