using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(CommentId), nameof(Locale), IsUnique = true)]
internal sealed class CommentRenderingEntity
{
    [Key] public Guid Id { get; set; }

    public Guid CommentId { get; set; }

    [Required] [MaxLength(20)] public string Locale { get; set; } = string.Empty;

    [Required] [MaxLength(2000)] public string Text { get; set; } = string.Empty;

    [Required] [MaxLength(200)] public string TranslatedBy { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
