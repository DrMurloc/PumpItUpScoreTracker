using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Catalog.Infrastructure.Entities
{
    internal sealed class ChartSkillArchiveEntity
    {
        [Key] public Guid Id { get; set; }
        public Guid ChartId { get; set; }
        [Required] [MaxLength(64)] public string SkillName { get; set; } = string.Empty;
        public bool IsHighlighted { get; set; }
        public DateTimeOffset ArchivedAt { get; set; }
    }
}
