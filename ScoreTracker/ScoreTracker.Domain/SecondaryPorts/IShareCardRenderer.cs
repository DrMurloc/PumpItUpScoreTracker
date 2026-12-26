using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IShareCardRenderer
{
    Task<byte[]> RenderTierListCard(TierListShareCard card, CancellationToken cancellationToken = default);

    Task<byte[]> RenderRecapCard(RecapShareCard card, CancellationToken cancellationToken = default);

    Task PrefetchImages(IReadOnlyList<string> urls, CancellationToken cancellationToken = default);
}
