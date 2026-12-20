using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ScoreLedger.Infrastructure.Entities;

[Index(nameof(UserId), nameof(StartedAt))]
internal sealed class ScoreSessionEntity
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid UserId { get; set; }

    [Required] public Guid MixId { get; set; }

    [Required]
    [MaxLength(32)]
    public string Source { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? AccountTag { get; set; }

    [MaxLength(100)] public string? CardId { get; set; }

    [Required]
    public DateTimeOffset StartedAt { get; set; }

    [Required] public DateTimeOffset LastActivityAt { get; set; }

    public int ScoreCount { get; set; }

    public int NewCount { get; set; }
    public int UpscoreCount { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }
}
