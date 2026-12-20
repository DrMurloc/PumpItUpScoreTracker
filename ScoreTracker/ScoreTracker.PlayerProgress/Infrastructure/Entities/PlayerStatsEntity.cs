using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.PlayerProgress.Infrastructure.Entities
{
    [PrimaryKey(nameof(SeasonId), nameof(UserId), nameof(MixId))]
    internal sealed class PlayerStatsEntity
    {
        public Guid UserId { get; set; }
        public Guid MixId { get; set; }

        public short SeasonId { get; set; }

        public double TotalPumbility { get; set; }
        public int TotalRating { get; set; }
        public int HighestLevel { get; set; }
        public int ClearCount { get; set; }

        public double SkillRating { get; set; }
        public double AverageSkillLevel { get; set; }
        public int AverageSkillScore { get; set; }
        public double SinglesRating { get; set; }
        public double AverageSinglesLevel { get; set; }
        public int AverageSinglesScore { get; set; }
        public double DoublesRating { get; set; }
        public double AverageDoublesLevel { get; set; }
        public int AverageDoublesScore { get; set; }
        public double CoOpRating { get; set; }
        public int AverageCoOpScore { get; set; }
        public double CompetitiveLevel { get; set; }
        public double SinglesCompetitiveLevel { get; set; }
        public double DoublesCompetitiveLevel { get; set; }

        public double HardmodeRating { get; set; }
        public double HardmodeSinglesRating { get; set; }
        public double HardmodeDoublesRating { get; set; }
        public int HardmodeChartsHeld { get; set; }
        public int HardmodeSinglesChartsHeld { get; set; }
        public int HardmodeDoublesChartsHeld { get; set; }

        public int? EstimatedPumbilityRank { get; set; }
        public int? EstimatedSinglesPumbilityRank { get; set; }
        public int? EstimatedDoublesPumbilityRank { get; set; }

        public DateTimeOffset? PumbilityBoardAsOf { get; set; }
    }
}
