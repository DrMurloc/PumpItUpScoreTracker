using ScoreTracker.Communities.Contracts;

namespace ScoreTracker.Communities.Domain;

internal interface IDiscordRoleRepository
{
    Task<CommunityDiscordServerRecord?> GetServer(Guid communityId, CancellationToken cancellationToken);

    Task<IReadOnlyList<CommunityDiscordServerRecord>> GetAllServers(CancellationToken cancellationToken);

    Task<IReadOnlyList<CommunityDiscordServerRecord>> GetServersByGuild(ulong guildId,
        CancellationToken cancellationToken);

    Task SaveServer(Guid communityId, ulong guildId, string guildName, DateTimeOffset designatedAt,
        CancellationToken cancellationToken);

    Task DeleteServer(Guid communityId, CancellationToken cancellationToken);

    Task<IReadOnlyList<CommunityTitleRoleRecord>> GetMappings(Guid communityId,
        CancellationToken cancellationToken);

    Task SaveMapping(Guid communityId, string titleName, ulong roleId, CancellationToken cancellationToken);

    Task DeleteMapping(Guid communityId, string titleName, CancellationToken cancellationToken);

    Task<IReadOnlyList<CommunityDiscordGrantRecord>> GetGrants(Guid communityId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<CommunityDiscordGrantRecord>> GetGrantsForUser(Guid userId,
        CancellationToken cancellationToken);

    Task SaveGrant(Guid communityId, Guid userId, ulong discordUserId, DateTimeOffset reconciledAt,
        CancellationToken cancellationToken);

    Task DeleteGrant(Guid communityId, Guid userId, CancellationToken cancellationToken);

    Task DeleteGrantsForCommunity(Guid communityId, CancellationToken cancellationToken);

    Task<IReadOnlySet<Guid>> GetOptedOutUsers(Guid communityId, CancellationToken cancellationToken);

    Task SaveOptOut(Guid communityId, Guid userId, DateTimeOffset optedOutAt,
        CancellationToken cancellationToken);

    Task<bool> DeleteOptOut(Guid communityId, Guid userId, CancellationToken cancellationToken);

    Task DeleteAllForCommunity(Guid communityId, CancellationToken cancellationToken);
}
