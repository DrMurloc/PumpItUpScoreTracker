using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.EventCompetition.Infrastructure.Entities
{
    internal sealed class MoMSessionChartEntity
    {
        public Guid SessionId { get; set; }
        public int Ordinal { get; set; }
        [Required] public Guid ChartId { get; set; }
        [Required] public int Score { get; set; }
        [Required] [MaxLength(20)] public string Plate { get; set; } = string.Empty;
        [Required] public bool IsBroken { get; set; }
        [Required] public int SessionScore { get; set; }
        [Required] public int BonusPoints { get; set; }
        public DateTimeOffset? PlayedAt { get; set; }
    }
}
