using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities
{
    internal class FolderCohortStatsEntity
    {
        public Guid MixId { get; set; }

        [MaxLength(16)] public string ChartType { get; set; } = string.Empty;

        public int Level { get; set; }

        public int Bucket { get; set; }

        public string PassHistogramJson { get; set; } = string.Empty;
    }
}
