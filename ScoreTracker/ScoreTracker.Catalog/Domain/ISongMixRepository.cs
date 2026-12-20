using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain;

internal interface ISongMixRepository
{
    Task SetChannel(MixEnum mix, Guid songId, Channel channel, CancellationToken cancellationToken = default);
}
