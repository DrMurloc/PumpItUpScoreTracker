using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities;

[Index(nameof(ChartId), nameof(MixId), IsUnique = true)]
internal sealed class ChartScoringLevelEntity
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid ChartId { get; set; }

    [Required] public Guid MixId { get; set; }

    [Required] public double ScoringLevel { get; set; }
}
