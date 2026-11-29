namespace ScoreTracker.ChartComments.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartCommentsQuery(
    Guid ChartId,
    CommentAudience Audience,
    CommentSort Sort = CommentSort.Top,
    int TakeRoots = 20,
    string? ReaderLocale = null,
    string? PreferredLocale = null) : IQuery<CommentPageRecord>;

[ExcludeFromCodeCoverage]
public sealed record GetChartCommentMarksQuery(
    Guid ChartId,
    CommentAudience Audience,
    string? ReaderLocale = null,
    string? PreferredLocale = null) : IQuery<IReadOnlyList<CommentRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetChartCommentScopeCountsQuery(Guid ChartId) : IQuery<IReadOnlyList<CommentScopeCountRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetMyCommentScopesQuery : IQuery<IReadOnlyList<CommentScopeRecord>>;

[ExcludeFromCodeCoverage]
public sealed record GetCommentConsentQuery(CommentAudience Audience) : IQuery<CommentConsentRecord>;

[ExcludeFromCodeCoverage]
public sealed record GetMyCommentTextQuery(Guid CommentId) : IQuery<string?>;
