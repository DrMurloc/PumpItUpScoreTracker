using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.ChartIntelligence.Infrastructure.Entities
{
    internal class PumbilityPoolCompositionEntity
    {
        public Guid MixId { get; set; }

        [MaxLength(64)] public string BandKey { get; set; } = string.Empty;

        [MaxLength(64)] public string? Title { get; set; }

        public double Floor { get; set; }

        public double? Ceiling { get; set; }

        public int Players { get; set; }

        public int ChartsPooled { get; set; }

        public double LevelSum { get; set; }

        public double LevelPart { get; set; }

        public double ScorePart { get; set; }

        public double PlatePart { get; set; }

        public string GradeCountsJson { get; set; } = string.Empty;

        public int PoolsCounted { get; set; }

        public DateTimeOffset ComputedAt { get; set; }
    }
}
