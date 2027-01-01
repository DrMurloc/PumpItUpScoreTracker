using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Catalog.Infrastructure.Entities;

internal sealed class PatchSongEntity
{
    [MaxLength(16)] public string Version { get; set; } = string.Empty;

    public int Place { get; set; }

    public DateOnly? Day { get; set; }

    [MaxLength(8)] public string State { get; set; } = string.Empty;

    public string Plan { get; set; } = string.Empty;

    public DateTimeOffset? AskedAt { get; set; }
}
