using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Catalog.Infrastructure.Entities;

internal sealed class MixVersionEntity
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid MixId { get; set; }

    [Required] [MaxLength(16)] public string Name { get; set; } = string.Empty;

    public DateOnly? ReleaseDate { get; set; }

    public int SortOrder { get; set; }
}
