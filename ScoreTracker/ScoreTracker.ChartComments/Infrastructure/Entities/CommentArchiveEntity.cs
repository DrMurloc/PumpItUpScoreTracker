using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(UserId))]
[PurgeKey(nameof(UserId))]
internal sealed class CommentArchiveEntity
{
    [Key] public Guid Id { get; set; }

    public Guid ChartId { get; set; }

    public Guid UserId { get; set; }

    [Required] [MaxLength(20)] public string Audience { get; set; } = string.Empty;

    public Guid? CommunityId { get; set; }

    [Required] [MaxLength(100)] public string CommunityName { get; set; } = string.Empty;

    public Guid? ParentCommentId { get; set; }

    [Required] [MaxLength(500)] public string Text { get; set; } = string.Empty;

    [MaxLength(20)] public string? SourceLanguage { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? EditedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? DeletedByUserId { get; set; }

    public DateTimeOffset ArchivedAt { get; set; }

    [Precision(9, 3)]
    public decimal? AnchorAt { get; set; }
}
