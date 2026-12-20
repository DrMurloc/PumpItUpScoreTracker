using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.ChartComments.Infrastructure.Entities;

[Index(nameof(CommentId))]
[Index(nameof(ReporterUserId))]
[PurgeKey(nameof(ReporterUserId))]
internal sealed class CommentReportEntity
{
    [Key] public Guid Id { get; set; }

    public Guid CommentId { get; set; }

    public Guid ReporterUserId { get; set; }

    [Required] [MaxLength(40)] public string Reason { get; set; } = string.Empty;

    [MaxLength(20)] public string? RenderingLocale { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CommunityResolvedAt { get; set; }

    public Guid? CommunityResolvedByUserId { get; set; }

    public DateTimeOffset? SiteResolvedAt { get; set; }

    public Guid? SiteResolvedByUserId { get; set; }
}
