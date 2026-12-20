using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

[Index(nameof(UserId), nameof(StartedAt))]
internal sealed class ImportResultEntity
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid UserId { get; set; }

    [Required] public Guid MixId { get; set; }

    [Required]
    [MaxLength(16)]
    public string Kind { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? CardId { get; set; }

    [Required] public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    [MaxLength(32)]
    public string? Outcome { get; set; }

    public Guid? SessionId { get; set; }

    public int? ScoreCount { get; set; }

    public DateTimeOffset? AcknowledgedAt { get; set; }
}
