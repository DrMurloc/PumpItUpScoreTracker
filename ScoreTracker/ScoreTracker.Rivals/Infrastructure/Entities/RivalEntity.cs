using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Rivals.Infrastructure.Entities;

internal sealed class RivalEntity
{
    [Key] public Guid Id { get; set; }

    public Guid OwnerUserId { get; set; }

    public Guid? TargetUserId { get; set; }

    [MaxLength(100)]
    public string? TargetTag { get; set; }

    public DateTimeOffset AddedAt { get; set; }
}
