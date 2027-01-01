namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLastRunsQuery(DateTimeOffset? CrashesSince = null) : IQuery<IReadOnlyList<LastRunRecord>>;
