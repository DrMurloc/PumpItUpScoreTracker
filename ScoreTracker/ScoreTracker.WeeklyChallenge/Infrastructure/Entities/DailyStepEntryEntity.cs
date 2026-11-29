using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Domain.Records;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Infrastructure.Entities
{
    [Index(nameof(UserId), nameof(ChartId), nameof(MixId), IsUnique = true)]
    internal sealed class DailyStepEntryEntity
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public Guid UserId { get; set; }
        public Guid ChartId { get; set; }
        public Guid MixId { get; set; }
        public int Score { get; set; }
        [MaxLength(32)] public string? Plate { get; set; }
        public bool IsBroken { get; set; }
        public double CompetitiveLevel { get; set; }
        public ChallengeEntrySource Source { get; set; }
        [MaxLength(256)] public string? Photo { get; set; }
    }
}
