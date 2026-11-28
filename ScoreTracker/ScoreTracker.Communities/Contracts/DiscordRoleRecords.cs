using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommunityDiscordServerRecord(Guid CommunityId, ulong GuildId, string GuildName,
    DateTimeOffset DesignatedAt, string CommunityName = "");

[ExcludeFromCodeCoverage]
public sealed record CommunityTitleRoleRecord(string TitleName, ulong RoleId);

[ExcludeFromCodeCoverage]
public sealed record DiscordRoleProgress(int Done, int Total)
{
    public int Percent => Total == 0 ? 100 : (int)(100L * Done / Total);
}

[ExcludeFromCodeCoverage]
public sealed record DiscordRolePassResult(int Changed, int Failed, BotRoleRefusal? Refusal = null,
    int? DiscordCode = null)
{
    public static readonly DiscordRolePassResult Nothing = new(0, 0);
}

[ExcludeFromCodeCoverage]
public sealed record CommunityDiscordGrantRecord(Guid CommunityId, Guid UserId, ulong DiscordUserId,
    DateTimeOffset LastReconciledAt);

[ExcludeFromCodeCoverage]
public sealed record CommunityTitleRoleView(string TitleName, string? ExclusivityGroup, ulong RoleId,
    string? RoleName, string? RoleColor, BotRoleBlockedReason? BlockedReason, int HolderCount)
{
    public bool RoleMissing => RoleName == null;
}

[ExcludeFromCodeCoverage]
public sealed record DiscordRolePlanRecord(Guid UserId, IReadOnlyList<string> Granting,
    IReadOnlyList<string> Revoking, string? BlockedTitle);

[ExcludeFromCodeCoverage]
public sealed record CommunityDiscordView(
    Guid CommunityId,
    Name CommunityName,
    CommunityDiscordServerRecord? Server,
    bool BotIsInServer,
    bool BotCanManageRoles,
    bool ViewerCanManage,
    bool ViewerHasDiscordLinked,
    IReadOnlyList<CommunityTitleRoleView> Mappings,
    int MemberCount,
    int MembersHoldingRoles,
    DateTimeOffset? LastReconciledAt)
{
    public IReadOnlyList<CommunityTitleRoleView> Blocked =>
        Mappings.Where(m => m.BlockedReason != null || m.RoleMissing).ToArray();
}

[ExcludeFromCodeCoverage]
public sealed record DiscordRoleChangeRecord(Guid UserId, Name PlayerName, Uri ProfileImage,
    IReadOnlyList<string> Granting, IReadOnlyList<string> Revoking, string? Note);
