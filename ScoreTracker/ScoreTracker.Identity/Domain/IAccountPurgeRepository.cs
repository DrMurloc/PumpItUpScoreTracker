namespace ScoreTracker.Identity.Domain;

internal interface IAccountPurgeRepository
{
    Task DeleteIdentityData(Guid userId, CancellationToken cancellationToken = default);

    Task DeleteUser(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetRemovedAccounts(CancellationToken cancellationToken = default);
}
