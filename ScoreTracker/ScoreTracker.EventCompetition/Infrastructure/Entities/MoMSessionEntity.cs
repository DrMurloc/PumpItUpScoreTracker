using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.EventCompetition.Infrastructure.Entities
{
    internal sealed class MoMSessionEntity
    {
        [Key] public Guid Id { get; set; }
        [Required] public Guid BoardId { get; set; }
        [Required] public Guid UserId { get; set; }
        public DateTimeOffset? PublishedAt { get; set; }
        [Required] public int TotalScore { get; set; }
        [Required] public int ChartsPlayed { get; set; }
        [Required] public long RestTime { get; set; }
        [Required] public double AverageDifficulty { get; set; }
        [Required] public double AverageGrade { get; set; }
        [Required] public byte LowestLevel { get; set; }
        [Required] public byte HighestLevel { get; set; }
        [MaxLength(500)] public string? VideoUrl { get; set; }
        [Required] public DateTimeOffset CreatedAt { get; set; }
        [Required] public DateTimeOffset UpdatedAt { get; set; }
    }
}
