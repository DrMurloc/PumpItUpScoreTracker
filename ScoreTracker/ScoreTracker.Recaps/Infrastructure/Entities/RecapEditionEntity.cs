using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Recaps.Infrastructure.Entities;

internal sealed class RecapEditionEntity
{
    [Key] [MaxLength(32)] public string Edition { get; set; } = string.Empty;

    public string Shared { get; set; } = string.Empty;

    public DateTimeOffset WorkedOutAt { get; set; }
}
