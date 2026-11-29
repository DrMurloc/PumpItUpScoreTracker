using ScoreTracker.ChartComments.Contracts;

namespace ScoreTracker.ChartComments.Domain;

internal interface ICommentRepository
{
    Task<IReadOnlyList<CommentRow>> GetForChart(Guid chartId, CommentAudience audience, Guid viewerId,
        CommentSort sort, int takeRoots, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentRow>> GetAnchoredForChart(Guid chartId, CommentAudience audience, Guid viewerId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<CommentAudience, int>> CountAnchoredForChart(Guid chartId, Guid viewerId,
        IReadOnlyList<CommentAudience> audiences, CancellationToken cancellationToken = default);

    Task<int> CountRoots(Guid chartId, CommentAudience audience, Guid viewerId,
        CancellationToken cancellationToken = default);

    Task<Comment?> GetById(Guid commentId, CancellationToken cancellationToken = default);

    Task<bool> HasReplies(Guid commentId, CancellationToken cancellationToken = default);

    Task Save(Comment comment, CancellationToken cancellationToken = default);

    Task WriteRevision(Guid commentId, string replacedText, DateTimeOffset replacedAt,
        CancellationToken cancellationToken = default);

    Task AddVote(Guid commentId, Guid userId, DateTimeOffset at, CancellationToken cancellationToken = default);

    Task RemoveVote(Guid commentId, Guid userId, CancellationToken cancellationToken = default);
}

internal sealed record CommentRow(
    Guid Id,
    Guid ChartId,
    Guid UserId,
    Guid? ParentCommentId,
    string Text,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    DateTimeOffset? DeletedAt,
    Guid? DeletedByUserId,
    int Votes,
    bool ViewerVoted,
    string? SourceLanguage = null,
    DateTimeOffset? TranslationQueuedAt = null,
    decimal? AnchorAt = null,
    bool IsNote = false);
