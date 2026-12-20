namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record BotGuild(ulong Id, string Name, bool CanManageRoles);

public enum BotRoleBlockedReason
{
    AboveBot,

    Managed,

    Everyone,

    BotCannotManageRoles
}

public enum BotRoleRefusal
{
    NoAccess,

    NoPermission,

    TwoFactorRequired,

    MemberGone,

    RoleGone,

    Other
}

[ExcludeFromCodeCoverage]
public sealed record BotGuildRole(ulong Id, string Name, string? Color,
    BotRoleBlockedReason? BlockedReason)
{
    public bool CanAssign => BlockedReason is null;
}
