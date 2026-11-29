using ScoreTracker.Domain.Records;

namespace ScoreTracker.Identity.Domain;

internal enum MergeState
{
    Active,
    Undone,
    Purging,
    Purged
}

internal sealed record MergeRequest(
    Guid Id,
    Guid SurvivorUserId,
    Guid RetiredUserId,
    IReadOnlyList<ExternalLoginRecord> MovedLogins,
    RetiredUserSnapshot Snapshot,
    MergeState State,
    DateTimeOffset CreatedAt,
    DateTimeOffset PurgeAfter,
    DateTimeOffset? PurgedAt);

internal sealed record RetiredUserSnapshot(bool IsPublic, string? GameTag);
