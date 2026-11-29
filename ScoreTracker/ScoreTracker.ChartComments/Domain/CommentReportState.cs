using ScoreTracker.ChartComments.Contracts;

namespace ScoreTracker.ChartComments.Domain;

internal sealed record CommentReportState(
    Guid Id,
    Guid CommentId,
    Guid ReporterUserId,
    CommentReportReason Reason,
    string? RenderingLocale,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CommunityResolvedAt = null,
    Guid? CommunityResolvedByUserId = null,
    DateTimeOffset? SiteResolvedAt = null,
    Guid? SiteResolvedByUserId = null);
