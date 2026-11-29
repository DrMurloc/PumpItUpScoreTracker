using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.EventCompetition.Infrastructure.Entities
{
    internal sealed class MoMSeasonEntity
    {
        [Key] public Guid Id { get; set; }
        public int? Year { get; set; }
        public byte? Quarter { get; set; }
        [Required] [MaxLength(100)] public string Name { get; set; } = string.Empty;
        [Required] public DateTimeOffset StartsAt { get; set; }
        [Required] public DateTimeOffset EndsAt { get; set; }
        [Required] public DateTimeOffset CreatedAt { get; set; }
    }
}
