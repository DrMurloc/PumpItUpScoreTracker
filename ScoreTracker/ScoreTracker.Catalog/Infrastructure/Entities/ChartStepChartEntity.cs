using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Catalog.Infrastructure.Entities;

internal sealed class ChartStepChartEntity
{
    [Key] public Guid ChartId { get; set; }

    [Required] [MaxLength(32)] public string Vintage { get; set; } = string.Empty;

    [Required] public DateTimeOffset UpdatedAt { get; set; }

    [Required] public byte[] Payload { get; set; } = Array.Empty<byte>();
}
