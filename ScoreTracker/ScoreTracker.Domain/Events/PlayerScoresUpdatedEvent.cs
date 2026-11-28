using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record PlayerScoresUpdatedEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    int SchemaVersion,
    Guid UserId,
    MixEnum Mix,
    IReadOnlyList<PlayerScoresUpdatedEvent.ScoreChange> Changes,
    Guid? SessionId = null,
    bool Announce = true,
    IReadOnlyList<string>? TitlesFound = null)
{
    public const int CurrentSchemaVersion = 1;

    public static PlayerScoresUpdatedEvent Create(DateTimeOffset occurredAt, Guid userId, MixEnum mix,
        IReadOnlyList<ScoreChange> changes, Guid? sessionId = null, bool announce = true,
        IReadOnlyList<string>? titlesFound = null)
    {
        return new PlayerScoresUpdatedEvent(Guid.NewGuid(), occurredAt, CurrentSchemaVersion, userId, mix, changes,
            sessionId, announce, titlesFound);
    }

    [ExcludeFromCodeCoverage]
    public sealed record ScoreChange(
        Guid ChartId,
        bool IsNewPass,
        int? OldScore,
        int? NewScore,
        string? Plate,
        bool IsBroken);
}
