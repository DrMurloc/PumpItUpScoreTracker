using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetCommunityTitleRoleCommand(Name CommunityName, string TitleName, ulong RoleId,
    IProgress<DiscordRoleProgress>? Progress = null) : IRequest<DiscordRolePassResult>;

[ExcludeFromCodeCoverage]
public sealed record RemoveCommunityTitleRoleCommand(Name CommunityName, string TitleName,
    bool TakeRoleBack = true, IProgress<DiscordRoleProgress>? Progress = null) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record UnlinkCommunityDiscordServerCommand(Name CommunityName,
    IProgress<DiscordRoleProgress>? Progress = null) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record ReconcileCommunityDiscordRolesCommand(Name CommunityName,
    IProgress<DiscordRoleProgress>? Progress = null) : IRequest<DiscordRolePassResult>;
