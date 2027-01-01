namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetLastRunsQuery : IQuery<IReadOnlyList<LastRunRecord>>;
