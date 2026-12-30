using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Catalog.Infrastructure.Entities;

internal sealed class ChartVideoEntity
{
    [Key] public Guid ChartId { get; set; }

    [Required] [MaxLength(64)] public string VideoUrl { get; set; } = string.Empty;

    [Required] [MaxLength(30)] public string ChannelName { get; set; } = string.Empty;
    public DateTimeOffset? LastUpdated { get; set; }

    [MaxLength(8)]
    public string? Side { get; set; }

    [Precision(6, 2)] public decimal? SongStartsAt { get; set; }
}