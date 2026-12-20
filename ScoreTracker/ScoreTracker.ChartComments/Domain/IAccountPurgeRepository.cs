namespace ScoreTracker.ChartComments.Domain;

internal interface IAccountPurgeRepository
{
    Task<IReadOnlyList<Guid>> DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default);
}
