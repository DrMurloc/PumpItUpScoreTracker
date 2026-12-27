using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class PermissionWords
{
    public static readonly IReadOnlyList<CommunityPermission> InOrder =
    [
        CommunityPermission.ManageInviteLinks, CommunityPermission.PromoteAdmins, CommunityPermission.ManageUsers,
        CommunityPermission.ManageChannelSubscriptions, CommunityPermission.ModerateComments, CommunityPermission.ManageDiscord
    ];

    public static string NameOf(this IStringLocalizer<App> l, CommunityPermission permission)
    {
        return permission switch
        {
            CommunityPermission.ManageInviteLinks => l["Manage invite links"],
            CommunityPermission.PromoteAdmins => l["Promote other admins"],
            CommunityPermission.ManageUsers => l["Manage users (ban/unban)"],
            CommunityPermission.ManageChannelSubscriptions => l["Manage channel subscriptions"],
            CommunityPermission.ModerateComments => l["Moderate comments (remove/mute)"],
            CommunityPermission.ManageDiscord => l["Manage Discord roles"],
            _ => ""
        };
    }

    public static string Listed(this IStringLocalizer<App> l, CommunityPermission permissions)
    {
        return string.Join(" · ", InOrder.Where(permission => permissions.HasFlag(permission)).Select(l.NameOf));
    }
}
