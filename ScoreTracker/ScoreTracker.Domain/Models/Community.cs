using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models.UserGroups;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models;

public sealed class Community : UserGroup
{
    public const CommunityPermission DefaultAdminPermissionsSeed =
        CommunityPermission.ManageInviteLinks | CommunityPermission.ManageUsers |
        CommunityPermission.ManageChannelSubscriptions | CommunityPermission.ModerateComments;

    private readonly Dictionary<Guid, CommunityPermission> _adminPermissions = new();
    private readonly Dictionary<Guid, Guid?> _grantedBy = new();
    private readonly HashSet<Guid> _banned = new();
    private readonly Dictionary<Guid, DateTimeOffset?> _joinedAt = new();

    public Community(Name name, Guid ownerId, CommunityPrivacyType privacyType, bool isRegional) : this(name,
        ownerId, privacyType,
        Array.Empty<Guid>(),
        Array.Empty<ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), isRegional)
    {
    }

    public Community(Name name, Guid ownerId, CommunityPrivacyType privacyType, IEnumerable<Guid> memberIds,
        IEnumerable<ChannelConfiguration> channels,
        IDictionary<Guid, DateOnly?> inviteCodes, bool isRegional) : base(name)
    {
        Name = name;
        OwnerId = ownerId;
        MemberIds = memberIds.Distinct().ToHashSet();
        Channels = channels.ToList();
        InviteCodes = inviteCodes;
        PrivacyType = privacyType;
        IsRegional = isRegional;
    }

    public Community(Name name, Guid ownerId, CommunityPrivacyType privacyType,
        IEnumerable<CommunityMember> members,
        IEnumerable<ChannelConfiguration> channels,
        IDictionary<Guid, DateOnly?> inviteCodes, bool isRegional,
        CommunityPermission defaultAdminPermissions, string? defaultLanguage) : base(name)
    {
        Name = name;
        OwnerId = ownerId;
        Channels = channels.ToList();
        InviteCodes = inviteCodes;
        PrivacyType = privacyType;
        IsRegional = isRegional;
        DefaultAdminPermissions = defaultAdminPermissions;
        DefaultLanguage = defaultLanguage;

        var memberIds = new HashSet<Guid>();
        foreach (var member in members)
        {
            _joinedAt[member.UserId] = member.JoinedAt;
            switch (member.Role)
            {
                case CommunityRole.Banned:
                    _banned.Add(member.UserId);
                    break;
                case CommunityRole.Admin:
                    memberIds.Add(member.UserId);
                    _adminPermissions[member.UserId] = member.Permissions;
                    _grantedBy[member.UserId] = member.GrantedBy;
                    break;
                default:
                    memberIds.Add(member.UserId);
                    break;
            }
        }

        MemberIds = memberIds;
    }

    public override Name Name { get; }
    public Guid OwnerId { get; private set; }
    public ISet<Guid> MemberIds { get; }
    public ICollection<ChannelConfiguration> Channels { get; }
    public CommunityPrivacyType PrivacyType { get; private set; }
    public IDictionary<Guid, DateOnly?> InviteCodes { get; }
    public bool IsRegional { get; }
    public Place? Place => Places.Of(Name, IsRegional);
    public bool RequiresCode => PrivacyType is CommunityPrivacyType.Private or CommunityPrivacyType.PublicWithCode;

    public CommunityPermission DefaultAdminPermissions { get; private set; } = DefaultAdminPermissionsSeed;

    public string? DefaultLanguage { get; private set; }

    public IReadOnlyCollection<Guid> BannedUserIds => _banned;

    public IReadOnlyCollection<CommunityMember> Members
    {
        get
        {
            var list = new List<CommunityMember>();
            foreach (var id in MemberIds) list.Add(Project(id));
            if (OwnerId != Guid.Empty && !MemberIds.Contains(OwnerId))
                list.Add(new CommunityMember(OwnerId, CommunityRole.Creator, CommunityPermission.All, null,
                    JoinedAtOf(OwnerId)));
            foreach (var id in _banned)
                list.Add(new CommunityMember(id, CommunityRole.Banned, CommunityPermission.None, null,
                    JoinedAtOf(id)));
            return list;
        }
    }

    public CommunityRole? RoleOf(Guid userId)
    {
        if (_banned.Contains(userId)) return CommunityRole.Banned;
        if (userId != Guid.Empty && userId == OwnerId) return CommunityRole.Creator;
        if (_adminPermissions.ContainsKey(userId)) return CommunityRole.Admin;
        if (MemberIds.Contains(userId)) return CommunityRole.Member;
        return null;
    }

    public CommunityPermission PermissionsOf(Guid userId)
    {
        if (userId != Guid.Empty && userId == OwnerId) return CommunityPermission.All;
        return _adminPermissions.TryGetValue(userId, out var permissions) ? permissions : CommunityPermission.None;
    }

    public bool HasPermission(Guid userId, CommunityPermission permission) =>
        (PermissionsOf(userId) & permission) == permission;

    public bool IsBanned(Guid userId) => _banned.Contains(userId);

    public void PromoteToAdmin(Guid actorId, Guid targetId, CommunityPermission permissions)
    {
        EnsureCanPromote(actorId, permissions);
        if (RoleOf(targetId) != CommunityRole.Member)
            throw new CommunityPermissionException("Only a current member can be promoted to admin.");
        MemberIds.Add(targetId);
        _adminPermissions[targetId] = permissions;
        _grantedBy[targetId] = actorId;
    }

    public void SetAdminPermissions(Guid actorId, Guid targetId, CommunityPermission permissions)
    {
        EnsureCanPromote(actorId, permissions);
        if (RoleOf(targetId) != CommunityRole.Admin)
            throw new CommunityPermissionException("Only an admin's permissions can be edited.");
        _adminPermissions[targetId] = permissions;
        _grantedBy[targetId] = actorId;
    }

    public void DemoteToMember(Guid actorId, Guid targetId)
    {
        if (RoleOf(targetId) != CommunityRole.Admin)
            throw new CommunityPermissionException("Only an admin can be demoted.");
        EnsureCanActOnAdmin(actorId, targetId);
        _adminPermissions.Remove(targetId);
        _grantedBy.Remove(targetId);
    }

    public void Ban(Guid actorId, Guid targetId)
    {
        if (!HasPermission(actorId, CommunityPermission.ManageUsers))
            throw new CommunityPermissionException("You cannot manage users.");
        if (targetId == OwnerId)
            throw new CommunityPermissionException("The creator cannot be banned.");
        if (RoleOf(targetId) == CommunityRole.Admin) EnsureCanActOnAdmin(actorId, targetId);
        MemberIds.Remove(targetId);
        _adminPermissions.Remove(targetId);
        _grantedBy.Remove(targetId);
        _banned.Add(targetId);
    }

    public void Unban(Guid actorId, Guid targetId)
    {
        if (!HasPermission(actorId, CommunityPermission.ManageUsers))
            throw new CommunityPermissionException("You cannot manage users.");
        if (!_banned.Contains(targetId))
            throw new CommunityPermissionException("That user is not banned.");
        _banned.Remove(targetId);
    }

    public void TransferCreator(Guid actorId, Guid targetId)
    {
        EnsureCreator(actorId);
        if (targetId == OwnerId)
            throw new CommunityPermissionException("That user is already the creator.");
        if (!MemberIds.Contains(targetId) || _banned.Contains(targetId))
            throw new CommunityPermissionException("The new creator must be a current member.");
        var previousOwner = OwnerId;
        OwnerId = targetId;
        _adminPermissions.Remove(targetId);
        _grantedBy.Remove(targetId);
        _adminPermissions[previousOwner] = CommunityPermission.All;
        _grantedBy[previousOwner] = targetId;
        MemberIds.Add(targetId);
    }

    public void SetDefaultAdminPermissions(Guid actorId, CommunityPermission permissions)
    {
        EnsureCreator(actorId);
        DefaultAdminPermissions = permissions;
    }

    public void SetPrivacy(Guid actorId, CommunityPrivacyType privacyType)
    {
        EnsureCreator(actorId);
        PrivacyType = privacyType;
    }

    public void SetDefaultLanguage(Guid actorId, string? culture)
    {
        EnsureCreator(actorId);
        DefaultLanguage = culture;
    }

    private void EnsureCreator(Guid actorId)
    {
        if (actorId == Guid.Empty || actorId != OwnerId)
            throw new CommunityPermissionException("Only the creator may do this.");
    }

    private void EnsureCanPromote(Guid actorId, CommunityPermission permissions)
    {
        if (!HasPermission(actorId, CommunityPermission.PromoteAdmins))
            throw new CommunityPermissionException("You cannot promote admins.");
        if ((PermissionsOf(actorId) & permissions) != permissions)
            throw new CommunityPermissionException("You cannot grant permissions you do not hold.");
    }

    private void EnsureCanActOnAdmin(Guid actorId, Guid targetId)
    {
        if (actorId == OwnerId) return;
        if (!HasPermission(actorId, CommunityPermission.PromoteAdmins))
            throw new CommunityPermissionException("You cannot manage other admins.");
        var targetPermissions = PermissionsOf(targetId);
        if ((PermissionsOf(actorId) & targetPermissions) != targetPermissions)
            throw new CommunityPermissionException("You cannot manage an admin with permissions you lack.");
    }

    private CommunityMember Project(Guid id)
    {
        if (id == OwnerId)
            return new CommunityMember(id, CommunityRole.Creator, CommunityPermission.All, null, JoinedAtOf(id));
        if (_adminPermissions.TryGetValue(id, out var permissions))
            return new CommunityMember(id, CommunityRole.Admin, permissions, _grantedBy.GetValueOrDefault(id),
                JoinedAtOf(id));
        return new CommunityMember(id, CommunityRole.Member, CommunityPermission.None, null, JoinedAtOf(id));
    }

    private DateTimeOffset? JoinedAtOf(Guid id) => _joinedAt.TryGetValue(id, out var joinedAt) ? joinedAt : null;

    public sealed record ChannelConfiguration(ulong ChannelId, string? Culture = null)
    {
    }
}
