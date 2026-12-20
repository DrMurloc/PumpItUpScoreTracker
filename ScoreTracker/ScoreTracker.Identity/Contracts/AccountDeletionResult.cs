using ScoreTracker.Domain.Records;

namespace ScoreTracker.Identity.Contracts;

public enum AccountDeletionOutcome
{
    Scheduled,

    AlreadyScheduled,

    BlockedByOwnedCommunities,

    NotPermitted
}

[ExcludeFromCodeCoverage]
public sealed record AccountDeletionResult(
    AccountDeletionOutcome Outcome,
    DateTimeOffset? PurgeAfter = null,
    IReadOnlyList<OwnedCommunityRecord>? OwnedCommunities = null)
{
    public IReadOnlyList<OwnedCommunityRecord> Blockers =>
        OwnedCommunities ?? Array.Empty<OwnedCommunityRecord>();
}
