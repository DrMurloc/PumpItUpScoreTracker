using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record PlayerScoreDataDeletedEvent(
    Guid UserId,
    MixEnum? Mix,
    bool BestScores,
    bool PlayHistory,
    bool RatingHistory,
    bool Highlights,
    bool Milestones);
