namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSearchCountsQuery : IQuery<IReadOnlyList<SearchCountRecord>>;
