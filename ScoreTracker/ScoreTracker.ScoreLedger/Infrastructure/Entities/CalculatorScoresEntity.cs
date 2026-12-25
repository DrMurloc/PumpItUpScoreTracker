using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScoreTracker.ScoreLedger.Infrastructure.Entities;

internal sealed class CalculatorScoresEntity
{
    [Key] [DatabaseGenerated(DatabaseGeneratedOption.None)] public Guid MixId { get; set; }
    public string Population { get; set; } = string.Empty;
    public string Spreads { get; set; } = string.Empty;
    public DateTimeOffset MeasuredAt { get; set; }
}
