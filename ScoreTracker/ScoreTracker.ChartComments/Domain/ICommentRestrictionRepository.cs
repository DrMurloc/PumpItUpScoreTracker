namespace ScoreTracker.ChartComments.Domain;

internal interface ICommentRestrictionRepository
{
    Task Save(CommentRestriction restriction, CancellationToken cancellationToken = default);

    Task<CommentRestriction?> GetActive(Guid userId, Guid communityId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentRestriction>> GetActiveForCommunity(Guid communityId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentRestriction>> GetActiveForUser(Guid userId,
        CancellationToken cancellationToken = default);
}
