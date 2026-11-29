using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayerHighlightRecord(
    Guid EventId,
    Guid UserId,
    string PlayerName,
    Uri Avatar,
    bool IsPublic,
    MixEnum Mix,
    DateTimeOffset OccurredAt,
    Guid? SessionId,
    IReadOnlyList<SignificantWin> Wins);
