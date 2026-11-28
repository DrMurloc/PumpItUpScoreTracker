using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(ChartId), nameof(Audience), nameof(CommunityId))]
[Index(nameof(ParentCommentId))]
[Index(nameof(UserId))]
internal sealed class CommentEntity
{
    [Key] public Guid Id { get; set; }

    public Guid ChartId { get; set; }

    public Guid UserId { get; set; }

    [Required] [MaxLength(20)] public string Audience { get; set; } = string.Empty;

    public Guid? CommunityId { get; set; }

    public Guid? ParentCommentId { get; set; }

    [Required] [MaxLength(500)] public string Text { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? SourceLanguage { get; set; }

    public DateTimeOffset? TranslationQueuedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? DeletedByUserId { get; set; }

    [Precision(9, 3)]
    public decimal? AnchorAt { get; set; }
}
