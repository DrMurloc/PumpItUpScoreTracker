using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Catalog.Infrastructure.Entities;

internal sealed class ChartMixLetterDifficultyEntity
{
    public Guid ChartId { get; set; }

    public Guid MixId { get; set; }

    [MaxLength(8)] public string LetterGrade { get; set; } = string.Empty;

    public double Percentile { get; set; }

    public double WeightedSum { get; set; }
}
