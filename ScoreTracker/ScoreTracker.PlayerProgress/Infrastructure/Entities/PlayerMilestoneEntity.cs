using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.PlayerProgress.Infrastructure.Entities;

[Index(nameof(UserId), nameof(MixId), nameof(OccurredAt))]
internal sealed class PlayerMilestoneEntity
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid UserId { get; set; }

    [Required] public Guid MixId { get; set; }

    public Guid? SessionId { get; set; }

    [Required] public DateTimeOffset OccurredAt { get; set; }

    [Required]
    [MaxLength(32)]
    public string Kind { get; set; } = string.Empty;

    public double? OldValue { get; set; }

    public double? NewValue { get; set; }

    [MaxLength(128)] public string? Title { get; set; }

    [MaxLength(64)]
    public string? Detail { get; set; }
}
