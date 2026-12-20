using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities;

internal sealed class ChartSimilarityEntity
{
    [Required] public Guid MixId { get; set; }

    [Required] public Guid ChartId { get; set; }

    [Required] public Guid SimilarChartId { get; set; }

    [Required] public double Score { get; set; }

    [Required] public string SignalsJson { get; set; } = string.Empty;

    [Required] public DateTimeOffset ComputedAt { get; set; }
}
