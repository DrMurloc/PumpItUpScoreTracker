namespace ScoreTracker.Catalog.Domain;

internal interface IExternalChartAliasRepository
{
    Task SaveAliases(string source, IEnumerable<ExternalChartAlias> aliases,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExternalChartAlias>> GetAliases(string source, CancellationToken cancellationToken = default);

    Task<int> CountUnresolved(string source, CancellationToken cancellationToken = default);

    Task<ExternalChartAlias?> GetAliasForChart(string source, Guid chartId,
        CancellationToken cancellationToken = default);

    Task ResolveAlias(string source, string externalKey, Guid chartId, DateTimeOffset resolvedAt,
        CancellationToken cancellationToken = default);
}
