using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.PlayerProgress.Infrastructure.Entities;

[Index(nameof(UserId), nameof(MixId), nameof(OccurredAt))]
[Index(nameof(OccurredAt))]
internal sealed class PlayerHighlightEntity
{
    [Key] public Guid EventId { get; set; }
    public Guid UserId { get; set; }
    public Guid MixId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public Guid? SessionId { get; set; }
    [Required] public string Payload { get; set; } = string.Empty;
    public int SchemaVersion { get; set; }
}
