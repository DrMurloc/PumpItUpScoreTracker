using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record ScoreHighlightsCapturedEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid UserId,
    MixEnum Mix,
    Guid? SessionId,
    IReadOnlyList<ScoreHighlightsCapturedEvent.HighlightedChange> Changes,
    IReadOnlyList<PlayerMilestoneRecord> Milestones,
    IReadOnlyList<TitleProgressDelta> TitleProgress,
    bool Announce = true)
{
    public static ScoreHighlightsCapturedEvent Create(DateTimeOffset occurredAt, Guid userId, MixEnum mix,
        Guid? sessionId, IReadOnlyList<HighlightedChange> changes,
        IReadOnlyList<PlayerMilestoneRecord>? milestones = null,
        IReadOnlyList<TitleProgressDelta>? titleProgress = null, bool announce = true)
    {
        return new ScoreHighlightsCapturedEvent(Guid.NewGuid(), occurredAt, userId, mix, sessionId, changes,
            milestones ?? Array.Empty<PlayerMilestoneRecord>(),
            titleProgress ?? Array.Empty<TitleProgressDelta>(), announce);
    }

    [ExcludeFromCodeCoverage]
    public sealed record HighlightedChange(
        Guid ChartId,
        bool IsNewPass,
        int? OldScore,
        int? NewScore,
        string? Plate,
        bool IsBroken,
        HighlightFlags Flags,
        HighlightDetail? Detail = null);
}
