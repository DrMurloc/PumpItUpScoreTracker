using ScoreTracker.ChartComments.Contracts;

namespace ScoreTracker.ChartComments.Domain;

internal sealed record CommentState(
    Guid Id,
    Guid ChartId,
    Guid UserId,
    CommentAudience Audience,
    Guid? ParentCommentId,
    string Text,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt = null,
    DateTimeOffset? DeletedAt = null,
    Guid? DeletedByUserId = null,
    string? SourceLanguage = null,
    DateTimeOffset? TranslationQueuedAt = null,
    decimal? AnchorAt = null);
