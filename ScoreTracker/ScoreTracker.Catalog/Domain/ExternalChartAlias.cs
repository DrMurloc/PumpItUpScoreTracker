namespace ScoreTracker.Catalog.Domain;

internal enum ExternalAliasStatus
{
    Auto,
    Manual,
    NotFound
}

[ExcludeFromCodeCoverage]
internal sealed record ExternalChartAlias(
    string ExternalKey,
    Guid? ChartId,
    ExternalAliasStatus Status,
    DateTimeOffset LastCheckedAt);
