using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Domain;

internal interface IPlayerNumberRepository
{
    Task Save(MixEnum mix, Guid userId, IReadOnlyList<PlayerNumber> numbers, CancellationToken cancellationToken);

    Task SaveForEveryone(MixEnum mix, IReadOnlyList<(Guid UserId, PlayerNumber Number)> numbers,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken);

    Task<ILookup<Guid, PlayerNumber>> GetNumbers(MixEnum mix, IReadOnlyCollection<PlayerNumberKind> kinds,
        CancellationToken cancellationToken);
}
