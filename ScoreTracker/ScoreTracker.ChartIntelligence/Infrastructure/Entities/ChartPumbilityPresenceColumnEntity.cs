using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities
{
    internal class ChartPumbilityPresenceColumnEntity
    {
        public Guid MixId { get; set; }

        public bool CountsBoardPlayers { get; set; }

        public int ColumnOrder { get; set; }

        [MaxLength(64)] public string Band { get; set; } = string.Empty;

        public int Players { get; set; }

        public int SitePlayers { get; set; }

        public DateTimeOffset ComputedAt { get; set; }
    }
}
