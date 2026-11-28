using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialPlayerEntity
{
    [Key] public int Id { get; set; }
    public Guid MixId { get; set; }
    [MaxLength(100)] public string Username { get; set; } = string.Empty;
    [MaxLength(400)] public string? AvatarUrl { get; set; }
    public Guid? UserId { get; set; }
    [MaxLength(20)] public string UserIdSource { get; set; } = "None";
    public DateTimeOffset LastSeenAt { get; set; }
}
