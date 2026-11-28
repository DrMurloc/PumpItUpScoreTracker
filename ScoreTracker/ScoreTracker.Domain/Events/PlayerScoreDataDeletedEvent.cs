using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record PlayerScoreDataDeletedEvent(
    Guid UserId,
    MixEnum? Mix,
    bool RatingHistory,
    bool Highlights,
    bool Milestones)
{
    public bool AnythingToDo => RatingHistory || Highlights || Milestones;
}
