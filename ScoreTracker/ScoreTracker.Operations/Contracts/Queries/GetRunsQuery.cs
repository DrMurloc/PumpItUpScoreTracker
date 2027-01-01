namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRunsQuery(string Name, int Count) : IQuery<IReadOnlyList<RunRecord>>;
