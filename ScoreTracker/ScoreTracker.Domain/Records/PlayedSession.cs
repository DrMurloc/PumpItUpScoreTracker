namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record PlayedSession(
    Guid UserId,
    IReadOnlyList<Guid> StoredSessionIds,
    DateTimeOffset LastActivityAt,
    int NewPasses,
    int Upscores,
    bool IsFirst);
