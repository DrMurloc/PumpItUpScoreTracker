namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record UnresolvedAliasRecord(string ExternalKey, DateTimeOffset LastCheckedAt);
