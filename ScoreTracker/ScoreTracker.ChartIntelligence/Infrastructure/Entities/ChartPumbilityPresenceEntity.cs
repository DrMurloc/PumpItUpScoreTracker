using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities
{
    internal class ChartPumbilityPresenceEntity
    {
        public Guid MixId { get; set; }

        public Guid ChartId { get; set; }

        public int ColumnOrder { get; set; }

        public bool CountsBoardPlayers { get; set; }

        public int Holders { get; set; }

        public double? SpotMin { get; set; }

        public double? SpotP25 { get; set; }

        public double? SpotMedian { get; set; }

        public double? SpotP75 { get; set; }

        public double? SpotMax { get; set; }

        [MaxLength(64)] public string? Dots { get; set; }

        public int FolderSpots { get; set; }

        public double? FolderP25 { get; set; }

        public double? FolderMedian { get; set; }

        public double? FolderP75 { get; set; }
    }
}
