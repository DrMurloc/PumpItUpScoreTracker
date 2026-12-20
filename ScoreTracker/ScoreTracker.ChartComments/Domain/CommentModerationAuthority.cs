using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartComments.Domain;

internal static class CommentModerationAuthority
{
    public static bool MayRemove(bool actorIsSiteAdmin, CommunityRole? actorRole,
        CommunityPermission actorPermissions, CommunityRole? authorRole)
    {
        if (actorIsSiteAdmin) return true;

        return actorRole switch
        {
            CommunityRole.Creator => authorRole != CommunityRole.Creator,
            CommunityRole.Admin => actorPermissions.HasFlag(CommunityPermission.ModerateComments) &&
                                   IsMemberTier(authorRole),
            _ => false
        };
    }

    public static bool MayMute(CommunityRole? actorRole, CommunityPermission actorPermissions,
        CommunityRole? targetRole)
    {
        if (targetRole == null) return false;

        return actorRole switch
        {
            CommunityRole.Creator => targetRole != CommunityRole.Creator,
            CommunityRole.Admin => actorPermissions.HasFlag(CommunityPermission.ModerateComments) &&
                                   IsMemberTier(targetRole),
            _ => false
        };
    }

    private static bool IsMemberTier(CommunityRole? role) =>
        role is null or CommunityRole.Member or CommunityRole.Banned;
}
