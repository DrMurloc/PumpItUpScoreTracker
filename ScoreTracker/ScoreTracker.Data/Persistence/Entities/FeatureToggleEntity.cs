using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Data.Persistence.Entities;

public sealed class FeatureToggleEntity
{
    [Key] [MaxLength(64)] public string Name { get; set; } = string.Empty;

    [MaxLength(16)] public string State { get; set; } = string.Empty;

    public DateTimeOffset ChangedAt { get; set; }
}
