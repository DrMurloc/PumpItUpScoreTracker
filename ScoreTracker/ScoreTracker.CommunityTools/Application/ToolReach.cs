using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class ToolReach
{
    public const string DiscordProvider = "Discord";

    private readonly IToolRepository _tools;
    private readonly IUserReader _users;

    public ToolReach(IToolRepository tools, IUserReader users)
    {
        _tools = tools;
        _users = users;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> DiscordAccounts(IEnumerable<Guid> makerIds,
        CancellationToken cancellationToken)
    {
        var ids = makerIds.Distinct().ToArray();
        if (ids.Length == 0) return new Dictionary<Guid, string>();

        return await _users.GetExternalLogins(ids, DiscordProvider, cancellationToken);
    }

    public async Task<bool> MakerHasDiscord(Guid makerId, CancellationToken cancellationToken)
    {
        return (await DiscordAccounts(new[] { makerId }, cancellationToken)).ContainsKey(makerId);
    }

    public async Task<bool> CanTakePlayers(Tool tool, CancellationToken cancellationToken)
    {
        return tool.CanTakePlayers(await MakerHasDiscord(tool.OwnerUserId, cancellationToken));
    }

    public async Task<IReadOnlyList<Guid>> ReadablePlayerIds(Guid toolId, CancellationToken cancellationToken)
    {
        var owner = await _tools.GetOwnerId(toolId, cancellationToken);
        if (owner is null) return Array.Empty<Guid>();

        var takesPlayers = Tool.TakesPlayers(toolId, await MakerHasDiscord(owner.Value, cancellationToken));
        return await _tools.GetReadablePlayerIds(toolId, takesPlayers, cancellationToken);
    }

    public async Task<bool> CanRead(Guid toolId, Guid userId, CancellationToken cancellationToken)
    {
        return (await ReadablePlayerIds(toolId, cancellationToken)).Contains(userId);
    }

    public async Task<int> CountConnectedPlayers(Tool tool, bool takesPlayers, CancellationToken cancellationToken)
    {
        return (await _tools.GetReadablePlayerIds(tool.Id, takesPlayers, cancellationToken))
            .Count(id => id != tool.OwnerUserId);
    }

    public async Task<int> CountConnectedPlayers(Tool tool, CancellationToken cancellationToken)
    {
        return await CountConnectedPlayers(tool, await CanTakePlayers(tool, cancellationToken), cancellationToken);
    }

    public async Task<int> CountConnectedPlayers(Guid toolId, CancellationToken cancellationToken)
    {
        var owner = await _tools.GetOwnerId(toolId, cancellationToken);
        if (owner is null) return 0;

        return (await ReadablePlayerIds(toolId, cancellationToken)).Count(id => id != owner.Value);
    }

    public async Task<IReadOnlyList<Guid>> ToolIdsReading(Guid userId, CancellationToken cancellationToken)
    {
        var reaching = await ToolsReading(userId, cancellationToken);
        return reaching.DirectToolIds.Union(reaching.PooledTools.Select(t => t.ToolId)).Distinct().ToArray();
    }

    public async Task<ToolsReaching> ToolsReading(Guid userId, CancellationToken cancellationToken)
    {
        var reaching = await _tools.GetToolsReaching(userId, cancellationToken);
        var linked = await DiscordAccounts(reaching.PooledTools.Select(t => t.OwnerUserId), cancellationToken);
        return reaching with
        {
            PooledTools = reaching.PooledTools
                .Where(t => Tool.TakesPlayers(t.ToolId, linked.ContainsKey(t.OwnerUserId)))
                .Where(t => !reaching.DirectToolIds.Contains(t.ToolId))
                .ToArray()
        };
    }
}
