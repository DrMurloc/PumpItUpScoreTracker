namespace ScoreTracker.Operations.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSiteStartsQuery(DateTimeOffset Since) : IQuery<IReadOnlyList<SiteStartRecord>>;
