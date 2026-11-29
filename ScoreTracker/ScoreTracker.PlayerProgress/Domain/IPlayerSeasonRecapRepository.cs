using ScoreTracker.PlayerProgress.Contracts.Recap;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IPlayerSeasonRecapRepository
{
    Task SaveRecap(Guid userId, MixEnum mix, PlayerRecap recap, CancellationToken cancellationToken);

    Task<PlayerRecap?> GetRecap(Guid userId, MixEnum mix, CancellationToken cancellationToken);

    Task<IEnumerable<Guid>> GetRecapUserIds(MixEnum mix, CancellationToken cancellationToken);
}
