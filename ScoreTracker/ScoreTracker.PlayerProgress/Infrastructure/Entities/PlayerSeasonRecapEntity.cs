using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.PlayerProgress.Infrastructure.Entities;

internal sealed class PlayerSeasonRecapEntity
{
    public Guid UserId { get; set; }

    public Guid MixId { get; set; }

    [Required] public string Payload { get; set; } = string.Empty;

    [Required] public int SchemaVersion { get; set; }

    [Required] public DateTimeOffset ComputedAt { get; set; }
}
