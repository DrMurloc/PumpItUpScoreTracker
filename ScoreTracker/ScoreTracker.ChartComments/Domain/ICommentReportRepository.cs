using ScoreTracker.ChartComments.Contracts;

namespace ScoreTracker.ChartComments.Domain;

internal interface ICommentReportRepository
{
    Task Save(CommentReport report, CancellationToken cancellationToken = default);

    Task<CommentReport?> GetById(Guid reportId, CancellationToken cancellationToken = default);

    Task<bool> HasOpenFrom(Guid commentId, Guid reporterUserId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentReport>> GetOpenForComment(Guid commentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReportQueueRow>> GetOpenForCommunities(IReadOnlyCollection<Guid> communityIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReportQueueRow>> GetOpenForSite(CancellationToken cancellationToken = default);

    Task<int> CountOpenForSite(CancellationToken cancellationToken = default);
}

internal sealed record ReportQueueRow(
    Guid ReportId,
    Guid CommentId,
    Guid ChartId,
    Guid AuthorUserId,
    Guid? CommunityId,
    string CommentText,
    Guid ReporterUserId,
    CommentReportReason Reason,
    DateTimeOffset ReportedAt,
    string? RenderingLocale = null);
