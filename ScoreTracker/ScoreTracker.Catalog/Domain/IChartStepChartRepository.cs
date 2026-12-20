namespace ScoreTracker.Catalog.Domain;

internal interface IChartStepChartRepository
{
    Task Replace(IReadOnlyDictionary<Guid, BankedStepChart> banked, CancellationToken cancellationToken = default);

    Task<BankedStepChart?> Get(Guid chartId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetBankedChartIds(CancellationToken cancellationToken = default);
}

internal sealed record BankedStepChart(string Vintage, DateTimeOffset UpdatedAt, byte[] Payload);
