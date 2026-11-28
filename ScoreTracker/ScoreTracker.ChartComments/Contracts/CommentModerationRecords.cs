using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartComments.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ReportedCommentRecord(
    Guid ReportId,
    Guid CommentId,
    Guid ChartId,
    Guid CommunityId,
    Name? CommunityName,
    Guid ReportedUserId,
    Name? ReportedUserName,
    Name? ReporterName,
    CommentReportReason Reason,
    DateTimeOffset ReportedAt);

[ExcludeFromCodeCoverage]
public sealed record SiteReportedCommentRecord(
    Guid ReportId,
    Guid CommentId,
    Guid ChartId,
    Guid? CommunityId,
    Name? CommunityName,
    Guid ReportedUserId,
    Name? ReportedUserName,
    Name? ReporterName,
    CommentReportReason Reason,
    DateTimeOffset ReportedAt,
    IReadOnlyList<CommentSpan> Body,
    string? ReporterSawLocale = null,
    IReadOnlyList<CommentSpan>? ReporterSawBody = null);

[ExcludeFromCodeCoverage]
public sealed record CommentRestrictionRecord(
    Guid UserId,
    Name? UserName,
    Guid RestrictedByUserId,
    Name? RestrictedByName,
    string? Reason,
    DateTimeOffset CreatedAt);
