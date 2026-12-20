using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities
{
    internal class PumbilityTierListEntryEntity
    {
        public Guid MixId { get; set; }

        [MaxLength(16)] public string ChartType { get; set; } = string.Empty;

        public int Level { get; set; }

        [MaxLength(64)] public string PeerKey { get; set; } = string.Empty;

        public Guid ChartId { get; set; }

        public int Appearances { get; set; }

        public int PeerCount { get; set; }

        [MaxLength(32)] public string Category { get; set; } = string.Empty;

        public int Order { get; set; }
    }
}
