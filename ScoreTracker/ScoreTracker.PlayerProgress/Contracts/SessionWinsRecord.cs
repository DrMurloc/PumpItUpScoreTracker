namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SessionWinsRecord(
    Guid UserId,
    Guid SessionId,
    DateTimeOffset OccurredAt,
    IReadOnlyList<SignificantWin> Wins);
