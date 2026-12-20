using System;

namespace ScoreTracker.SharedKernel.Enums
{
    [Flags]
    public enum CommunityPermission
    {
        None = 0,
        ManageInviteLinks = 1 << 0,
        PromoteAdmins = 1 << 1,
        ManageUsers = 1 << 2,
        ManageChannelSubscriptions = 1 << 3,
        ModerateComments = 1 << 4,

        ManageDiscord = 1 << 5,
        All = ManageInviteLinks | PromoteAdmins | ManageUsers | ManageChannelSubscriptions |
              ModerateComments | ManageDiscord
    }
}
