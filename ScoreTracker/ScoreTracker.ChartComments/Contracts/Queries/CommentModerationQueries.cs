namespace ScoreTracker.ChartComments.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOpenCommentReportsQuery(Guid? CommunityId = null)
    : IQuery<IReadOnlyList<ReportedCommentRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetSiteReportedCommentsQuery : IQuery<IReadOnlyList<SiteReportedCommentRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetSiteReportedCommentCountQuery : IQuery<int>;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityCommentRestrictionsQuery(Guid CommunityId)
    : IQuery<IReadOnlyList<CommentRestrictionRecord>>;
