using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.WeeklyChallenge.Infrastructure.Entities
{
    [Index(nameof(UserId), nameof(MixId))]
    internal sealed class UserDailyStepPlacingEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public Guid UserId { get; set; }
        public Guid ChartId { get; set; }
        public Guid MixId { get; set; }
        public DateTimeOffset ForDate { get; set; }
        public bool IsLimbo { get; set; }
        public int Place { get; set; }
        public int Score { get; set; }
        [MaxLength(32)] public string? Plate { get; set; }
        public bool IsBroken { get; set; }
        public double CompetitiveLevel { get; set; }
        public ChallengeEntrySource? Source { get; set; }
    }
}
