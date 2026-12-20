namespace ScoreTracker.CommunityTools.Domain;

internal interface IToolKeyRepository
{
    Task<IReadOnlyList<ToolApiKeyRecord>> GetKeys(Guid toolId, CancellationToken cancellationToken = default);

    Task AddKey(Guid toolId, Guid keyId, string name, string hash, string last4, DateTimeOffset createdAt,
        DateTimeOffset? expiresAt, CancellationToken cancellationToken = default);

    Task RevokeKey(Guid toolId, Guid keyId, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task<ToolKeyResolution?> ResolveToolByKeyHash(string hash, DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolInviteCodeRecord>> GetInviteCodes(Guid toolId,
        CancellationToken cancellationToken = default);

    Task AddInviteCode(Guid toolId, Guid code, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task RevokeInviteCode(Guid toolId, Guid code, DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task SetInviteCodeNote(Guid toolId, Guid code, string? note,
        CancellationToken cancellationToken = default);

    Task<Guid?> ResolveToolByInviteCode(Guid code, CancellationToken cancellationToken = default);
}

[ExcludeFromCodeCoverage]
internal sealed record ToolKeyResolution(Guid ToolId, string KeyName, bool IsExpired);

[ExcludeFromCodeCoverage]
internal sealed record ToolInviteCodeRecord(Guid Code, string? Note, DateTimeOffset CreatedAt);

[ExcludeFromCodeCoverage]
internal sealed record ToolApiKeyRecord(
    Guid Id,
    string Name,
    string Last4,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset? RevokedAt);
