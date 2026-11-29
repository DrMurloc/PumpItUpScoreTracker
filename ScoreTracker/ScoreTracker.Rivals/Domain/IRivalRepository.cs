namespace ScoreTracker.Rivals.Domain;

internal interface IRivalRepository
{
    Task<IReadOnlyList<RivalEdge>> GetRivalsOwnedBy(Guid ownerUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RivalEdge>> GetRivalsTargeting(Guid targetUserId, CancellationToken cancellationToken);

    Task<RivalEdge?> GetEdge(Guid edgeId, CancellationToken cancellationToken);

    Task<bool> EdgeExists(Guid ownerUserId, Guid? targetUserId, string? targetTag,
        CancellationToken cancellationToken);

    Task Add(RivalEdge edge, CancellationToken cancellationToken);

    Task<bool> Remove(Guid edgeId, CancellationToken cancellationToken);

    Task<bool> IsBlockedEitherWay(Guid userId, Guid otherUserId, CancellationToken cancellationToken);

    Task Block(Guid userId, Guid blockedUserId, DateTimeOffset at, CancellationToken cancellationToken);

    Task Unblock(Guid userId, Guid blockedUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RivalBlockRecord>> GetBlockedBy(Guid userId, CancellationToken cancellationToken);

    Task<int> PromoteTagToUser(string tag, Guid userId, CancellationToken cancellationToken);

    Task<int> RenameTag(string oldTag, string newTag, CancellationToken cancellationToken);
}

internal sealed record RivalEdge(
    Guid Id,
    Guid OwnerUserId,
    Guid? TargetUserId,
    string? TargetTag,
    DateTimeOffset AddedAt);

internal sealed record RivalBlockRecord(Guid BlockedUserId, DateTimeOffset CreatedAt);
