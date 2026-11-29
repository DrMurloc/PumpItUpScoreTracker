using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(CommentId))]
internal sealed class CommentRevisionEntity
{
    [Key] public Guid Id { get; set; }

    public Guid CommentId { get; set; }

    [Required] [MaxLength(500)] public string Text { get; set; } = string.Empty;

    public DateTimeOffset ReplacedAt { get; set; }
}
