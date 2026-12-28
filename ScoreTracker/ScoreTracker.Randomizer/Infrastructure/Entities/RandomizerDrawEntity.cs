using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Randomizer.Infrastructure.Entities
{
    internal sealed class RandomizerDrawEntity
    {
        [Key] public Guid Id { get; set; }

        public Guid? UserId { get; set; }
        public Guid? TournamentId { get; set; }

        public string? Name { get; set; }

        public Guid Slug { get; set; }

        [Required] public string Mix { get; set; } = "Phoenix";
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }

        public string? Plan { get; set; }

        [MaxLength(250)] public string? WhosPlaying { get; set; }

        public DateTimeOffset? DoneAt { get; set; }
    }
}
