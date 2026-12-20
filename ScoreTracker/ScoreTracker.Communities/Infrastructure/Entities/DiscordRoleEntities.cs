using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Communities.Infrastructure.Entities;

[Index(nameof(CommunityId), IsUnique = true)]
internal sealed class CommunityDiscordServerEntity
{
    [Key] public Guid Id { get; set; }
    public Guid CommunityId { get; set; }
    public ulong GuildId { get; set; }

    [MaxLength(128)] public string GuildName { get; set; } = string.Empty;

    public DateTimeOffset DesignatedAt { get; set; }
}

[Index(nameof(CommunityId), nameof(TitleName), IsUnique = true)]
[Index(nameof(CommunityId), nameof(RoleId), IsUnique = true)]
internal sealed class CommunityTitleRoleEntity
{
    [Key] public Guid Id { get; set; }
    public Guid CommunityId { get; set; }

    [MaxLength(64)] public string TitleName { get; set; } = string.Empty;

    public ulong RoleId { get; set; }
}

[Index(nameof(CommunityId), nameof(UserId), IsUnique = true)]
[Index(nameof(UserId))]
internal sealed class CommunityDiscordGrantEntity
{
    [Key] public Guid Id { get; set; }
    public Guid CommunityId { get; set; }

    public Guid UserId { get; set; }

    public ulong DiscordUserId { get; set; }
    public DateTimeOffset LastReconciledAt { get; set; }
}

[Index(nameof(CommunityId), nameof(UserId), IsUnique = true)]
[Index(nameof(UserId))]
internal sealed class CommunityDiscordOptOutEntity
{
    [Key] public Guid Id { get; set; }
    public Guid CommunityId { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset OptedOutAt { get; set; }
}
