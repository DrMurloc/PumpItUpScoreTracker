using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Rivals.Infrastructure.Entities;

internal sealed class RivalInviteCodeEntity
{
    [Key] public Guid UserId { get; set; }

    [MaxLength(20)] public string Code { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
