namespace ScoreTracker.Identity.Domain;

internal sealed record AccountDeletionRequest(
    Guid Id,
    Guid UserId,
    DateTimeOffset RequestedAt,
    DateTimeOffset PurgeAfter,
    DateTimeOffset? CancelledAt,
    DateTimeOffset? PurgedAt,
    bool WasPublic,
    string? GameTag)
{
    public bool IsPending => CancelledAt == null && PurgedAt == null;
}
