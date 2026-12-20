using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.EventCompetition.Infrastructure.Entities
{
    internal sealed class MoMBoardEntity
    {
        [Key] public Guid Id { get; set; }
        [Required] public Guid SeasonId { get; set; }
        [Required] public Guid MixId { get; set; }
        [Required] public byte ChartType { get; set; }
        [Required] public string ScoringConfig { get; set; } = string.Empty;
    }
}
