using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IPlayerScoreDataRepository
{
    Task DeleteHistory(Guid userId, MixEnum? mix, CancellationToken cancellationToken = default);

    Task DeleteHighlights(Guid userId, MixEnum? mix, CancellationToken cancellationToken = default);

    Task DeleteMilestones(Guid userId, MixEnum? mix, CancellationToken cancellationToken = default);

    Task DeleteForSession(Guid userId, Guid sessionId, CancellationToken cancellationToken = default);
}
