namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCrashesQuery(DateTimeOffset Since) : IQuery<IReadOnlyList<RunRecord>>;
