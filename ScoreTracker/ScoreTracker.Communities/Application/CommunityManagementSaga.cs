using MassTransit;
using MediatR;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Communities.Contracts.Events;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Communities.Application;

internal sealed class CommunityManagementSaga :
    IRequestHandler<PromoteMemberCommand>,
    IRequestHandler<SetMemberPermissionsCommand>,
    IRequestHandler<DemoteMemberCommand>,
    IRequestHandler<BanMemberCommand>,
    IRequestHandler<UnbanMemberCommand>,
    IRequestHandler<TransferCommunityOwnershipCommand>,
    IRequestHandler<SetCommunityPrivacyCommand>,
    IRequestHandler<SetDefaultAdminPermissionsCommand>,
    IRequestHandler<SetCommunityLanguageCommand>,
    IRequestHandler<DeleteCommunityCommand>,
    IRequestHandler<GetMyCommunityRoleQuery, CommunityRoleRecord>,
    IRequestHandler<GetMyCommunityRolesQuery, IEnumerable<MyCommunityRoleRecord>>,
    IRequestHandler<GetCommunityMemberRolesQuery, IEnumerable<CommunityMemberRoleRecord>>,
    IRequestHandler<GetCommunityNamesQuery, IReadOnlyDictionary<Guid, Name>>,
    IRequestHandler<GetCommunityRosterQuery, IEnumerable<CommunityMemberRecord>>
{
    private readonly IBus _bus;
    private readonly ICommunityRepository _communities;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IDiscordRoleService _discordRoles;
    private readonly CommunityFinder _finder;
    private readonly IMediator _mediator;
    private readonly IDiscordRoleRepository _roleConfiguration;

    public CommunityManagementSaga(ICommunityRepository communities, ICurrentUserAccessor currentUser,
        IMediator mediator, IBus bus, IDiscordRoleService discordRoles,
        IDiscordRoleRepository roleConfiguration, CommunityFinder finder)
    {
        _finder = finder;
        _communities = communities;
        _currentUser = currentUser;
        _mediator = mediator;
        _bus = bus;
        _discordRoles = discordRoles;
        _roleConfiguration = roleConfiguration;
    }

    public Task Handle(PromoteMemberCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.PromoteToAdmin(_currentUser.User.Id, request.UserId, request.Permissions), cancellationToken);

    public Task Handle(SetMemberPermissionsCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.SetAdminPermissions(_currentUser.User.Id, request.UserId, request.Permissions),
            cancellationToken);

    public Task Handle(DemoteMemberCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.DemoteToMember(_currentUser.User.Id, request.UserId), cancellationToken);

    public Task Handle(BanMemberCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.Ban(_currentUser.User.Id, request.UserId), cancellationToken, request.UserId);

    public Task Handle(UnbanMemberCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.Unban(_currentUser.User.Id, request.UserId), cancellationToken, request.UserId);

    public async Task Handle(TransferCommunityOwnershipCommand request, CancellationToken cancellationToken)
    {
        if (await _mediator.Send(new GetPendingAccountDeletionQuery(request.UserId), cancellationToken) != null)
            throw new DeniedFromCommunityException(
                "That player's account is scheduled for deletion, so they can't take over a community.");

        await Mutate(request.CommunityName, community =>
            community.TransferCreator(_currentUser.User.Id, request.UserId), cancellationToken);
    }

    public Task Handle(SetCommunityPrivacyCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.SetPrivacy(_currentUser.User.Id, request.PrivacyType), cancellationToken);

    public Task Handle(SetDefaultAdminPermissionsCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.SetDefaultAdminPermissions(_currentUser.User.Id, request.Permissions), cancellationToken);

    public Task Handle(SetCommunityLanguageCommand request, CancellationToken cancellationToken) =>
        Mutate(request.CommunityName, community =>
            community.SetDefaultLanguage(_currentUser.User.Id,
                SupportedCultures.NormalizeOrNull(request.Culture)), cancellationToken);

    public async Task Handle(DeleteCommunityCommand request, CancellationToken cancellationToken)
    {
        var community = await Load(request.CommunityName, cancellationToken);
        if (community.RoleOf(_currentUser.User.Id) != CommunityRole.Creator)
            throw new CommunityPermissionException("Only the creator may delete the community.");

        if (SystemCommunities.IsSystem(community.Name, community.IsRegional))
            throw new CommunityPermissionException("This community belongs to the site and can't be deleted.");

        if (await _communities.GetCommunityId(community.Name, cancellationToken) is { } communityId)
        {
            await _discordRoles.RevokeAll(communityId, cancellationToken);
            await _roleConfiguration.DeleteAllForCommunity(communityId, cancellationToken);
        }

        var deletedId = await _communities.DeleteCommunity(community.Name, cancellationToken);

        if (deletedId is { } id)
            await _bus.Publish(new CommunityDeletedEvent(id, community.Name), cancellationToken);
    }

    public async Task<CommunityRoleRecord> Handle(GetMyCommunityRoleQuery request,
        CancellationToken cancellationToken)
    {
        var community = await _finder.Find(request.CommunityName, cancellationToken);
        if (community == null || !_currentUser.IsLoggedIn)
            return new CommunityRoleRecord(null, CommunityPermission.None);
        var userId = _currentUser.User.Id;
        return new CommunityRoleRecord(community.RoleOf(userId), community.PermissionsOf(userId));
    }

    public async Task<IEnumerable<MyCommunityRoleRecord>> Handle(GetMyCommunityRolesQuery request,
        CancellationToken cancellationToken) =>
        _currentUser.IsLoggedIn
            ? await _communities.GetUserRoles(_currentUser.User.Id, cancellationToken)
            : Array.Empty<MyCommunityRoleRecord>();

    public async Task<IEnumerable<CommunityMemberRoleRecord>> Handle(GetCommunityMemberRolesQuery request,
        CancellationToken cancellationToken) =>
        await _communities.GetMemberRoles(request.CommunityId, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Name>> Handle(GetCommunityNamesQuery request,
        CancellationToken cancellationToken) =>
        await _communities.GetCommunityNames(request.CommunityIds, cancellationToken);

    public async Task<IEnumerable<CommunityMemberRecord>> Handle(GetCommunityRosterQuery request,
        CancellationToken cancellationToken)
    {
        if (await _finder.NameOf(request.CommunityName, cancellationToken) is not { } name)
            return Array.Empty<CommunityMemberRecord>();
        var roster = await _communities.GetRoster(name, cancellationToken);

        if (_currentUser.IsLoggedIn && roster.Any(m => m.UserId == _currentUser.User.Id)) return roster;
        return roster.Where(m => m.IsPublic).ToArray();
    }

    private async Task Mutate(Name communityName, Action<Community> action,
        CancellationToken cancellationToken, Guid? affectedUserId = null)
    {
        var community = await Load(communityName, cancellationToken);
        action(community);
        await _communities.SaveCommunity(community, cancellationToken);

        if (affectedUserId is { } userId &&
            await _communities.GetCommunityId(community.Name, cancellationToken) is { } communityId)
            await _bus.Publish(new ReconcileDiscordRolesCommand(communityId, userId), cancellationToken);
    }

    private async Task<Community> Load(Name communityName, CancellationToken cancellationToken) =>
        await _finder.Find(communityName, cancellationToken)
        ?? throw new CommunityNotFoundException();
}
