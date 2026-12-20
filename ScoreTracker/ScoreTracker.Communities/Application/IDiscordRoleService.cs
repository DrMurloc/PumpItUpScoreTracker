using ScoreTracker.Communities.Contracts;

namespace ScoreTracker.Communities.Application;

internal interface IDiscordRoleService
{
    Task ReconcileOne(Guid communityId, Guid userId, CancellationToken cancellationToken);

    Task<DiscordRolePassResult> ReconcileCommunity(Guid communityId, CancellationToken cancellationToken,
        IProgress<DiscordRoleProgress>? progress = null);

    Task ReconcileGuildMember(ulong guildId, ulong discordUserId, CancellationToken cancellationToken);

    Task RemoveAllForUser(Guid userId, CancellationToken cancellationToken);

    Task RevokeAll(Guid communityId, CancellationToken cancellationToken,
        IProgress<DiscordRoleProgress>? progress = null);

    Task<IReadOnlyList<DiscordRolePlanRecord>> PreviewCommunity(Guid communityId,
        CancellationToken cancellationToken);

    Task RevokeRole(Guid communityId, ulong roleId, CancellationToken cancellationToken,
        IProgress<DiscordRoleProgress>? progress = null);

    Task<int> SweepAll(CancellationToken cancellationToken);

    Task ReconcileUserEverywhere(Guid userId, CancellationToken cancellationToken);
}
