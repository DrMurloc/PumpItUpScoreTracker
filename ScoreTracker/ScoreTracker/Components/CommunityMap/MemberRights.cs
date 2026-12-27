using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.CommunityMap;

public sealed record MemberRights(CommunityRole? Role, CommunityPermission Permissions)
{
    public bool IsCreator => Role == CommunityRole.Creator;

    public bool Manages => Role is CommunityRole.Creator or CommunityRole.Admin;

    public static MemberRights Of(Community community, User? reader)
    {
        return reader != null && community.RoleOf(reader.Id) is { } role and not CommunityRole.Banned
            ? new MemberRights(role, community.PermissionsOf(reader.Id))
            : new MemberRights(null, CommunityPermission.None);
    }

    public bool Can(CommunityPermission permission)
    {
        return Permissions.HasFlag(permission);
    }

    public IEnumerable<MemberAct> On(MemberHere member)
    {
        var (isAMember, isAnAdmin) = (member.Role == CommunityRole.Member, member.Role == CommunityRole.Admin);
        if (Can(CommunityPermission.PromoteAdmins) && isAMember) yield return MemberAct.Promote;
        if (Can(CommunityPermission.PromoteAdmins) && isAnAdmin)
        {
            yield return MemberAct.EditPermissions;
            yield return MemberAct.Demote;
        }

        if (member.Here.IsYou) yield break;
        if (IsCreator && (isAMember || isAnAdmin)) yield return MemberAct.MakeCreator;
        if (member.IsMuted is { } isMuted && ((Can(CommunityPermission.ModerateComments) && isAMember) || (IsCreator && isAnAdmin)))
            yield return isMuted ? MemberAct.Unmute : MemberAct.Mute;
        if (Can(CommunityPermission.ManageUsers) && (isAMember || isAnAdmin)) yield return MemberAct.Ban;
        if (Can(CommunityPermission.ManageUsers) && member.Role == CommunityRole.Banned) yield return MemberAct.Unban;
    }
}
