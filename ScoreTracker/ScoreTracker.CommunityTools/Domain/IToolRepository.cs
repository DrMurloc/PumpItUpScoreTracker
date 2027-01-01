using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.CommunityTools.Domain;

internal interface IToolRepository
{
    Task<Tool?> GetTool(Guid toolId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Tool>> GetToolsOwnedBy(Guid ownerUserId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Tool>> GetAllTools(CancellationToken cancellationToken = default);

    Task<int> CountByVisibility(ToolVisibility visibility, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolInBriefRecord>> GetAllInBrief(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Tool>> GetToolsByVisibility(ToolVisibility visibility,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, string>> GetNames(IReadOnlyCollection<Guid> toolIds,
        CancellationToken cancellationToken = default);

    Task Save(Tool tool, CancellationToken cancellationToken = default);

    Task<int> SaveUnlessConnected(Tool tool, CancellationToken cancellationToken = default);

    Task<bool> SaveVerification(Tool tool, string secretHash, CancellationToken cancellationToken = default);

    Task DeleteTool(Guid toolId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> MoveTools(Guid fromUserId, Guid toUserId, CancellationToken cancellationToken = default);

    Task<Guid?> GetOwnerId(Guid toolId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolShareRecord>> GetSharesForTool(Guid toolId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolShareRecord>> GetSharesForUser(Guid userId,
        CancellationToken cancellationToken = default);

    Task GrantShare(Guid toolId, Guid userId, ShareSource source, DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task<bool> Connect(Guid toolId, Guid userId, bool acceptsSession, DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task RevokeShare(Guid toolId, Guid userId, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task BlockTool(Guid toolId, Guid userId, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task UnblockTool(Guid toolId, Guid userId, CancellationToken cancellationToken = default);

    Task<bool> GetShareWithAllTools(Guid userId, CancellationToken cancellationToken = default);

    Task SetShareWithAllTools(Guid userId, bool share, DateTimeOffset at,
        CancellationToken cancellationToken = default);

    Task<ToolsReaching> GetToolsReaching(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetReadablePlayerIds(Guid toolId, bool takesPlayers,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> CountPlayersOf(IReadOnlyCollection<Guid> toolIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> CountKeysFor(IReadOnlyCollection<Guid> toolIds,
        DateTimeOffset asOf, CancellationToken cancellationToken = default);
}

[ExcludeFromCodeCoverage]
internal sealed record ToolShareRecord(Guid ToolId, Guid UserId, ShareSource Source, DateTimeOffset GrantedAt);

[ExcludeFromCodeCoverage]
internal sealed record ToolsReaching(IReadOnlyList<Guid> DirectToolIds, IReadOnlyList<PooledTool> PooledTools)
{
    public bool SharesWithAllTools { get; init; }
}

[ExcludeFromCodeCoverage]
internal sealed record PooledTool(Guid ToolId, Guid OwnerUserId);
