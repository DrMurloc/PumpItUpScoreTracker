namespace ScoreTracker.Catalog.Domain;

internal interface IChartStepChartRepository
{
    Task Replace(IReadOnlyDictionary<Guid, BankedStepChart> banked, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> GetChartsWithOne(IReadOnlyCollection<Guid> among, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetVintages(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<(Guid ChartId, string Key)>> GetKeysOf(string vintage, string source, CancellationToken cancellationToken = default);

    Task<BankedStepChart?> Get(Guid chartId, CancellationToken cancellationToken = default);
}

internal sealed record BankedStepChart(string Vintage, DateTimeOffset UpdatedAt, byte[] Payload);
