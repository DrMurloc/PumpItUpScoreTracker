namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRunHistoryQuery(IReadOnlyCollection<string> Names, int Count) : IQuery<IReadOnlyList<PastRunRecord>>;
