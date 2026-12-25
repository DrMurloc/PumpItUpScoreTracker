using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Recaps.Infrastructure.Entities;

internal sealed class RecapMorningEntity
{
    [Key] [MaxLength(32)] public string Edition { get; set; } = string.Empty;

    public byte[]? Morning { get; set; }
}
