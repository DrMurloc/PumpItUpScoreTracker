namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetUnresolvedAliasCountQuery(string Source = ExternalAliasSources.PiuCenter) : IQuery<int>;
