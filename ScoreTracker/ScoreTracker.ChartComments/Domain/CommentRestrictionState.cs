namespace ScoreTracker.ChartComments.Domain;

internal sealed record CommentRestrictionState(
    Guid Id,
    Guid UserId,
    Guid CommunityId,
    Guid RestrictedByUserId,
    string? Reason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LiftedAt = null);
