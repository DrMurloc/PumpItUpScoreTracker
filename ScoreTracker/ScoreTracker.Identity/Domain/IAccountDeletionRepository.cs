namespace ScoreTracker.Identity.Domain;

internal interface IAccountDeletionRepository
{
    Task Save(AccountDeletionRequest request, CancellationToken cancellationToken = default);

    Task<AccountDeletionRequest?> GetPending(Guid userId, CancellationToken cancellationToken = default);

    Task<IEnumerable<AccountDeletionRequest>> GetPurgeable(DateTimeOffset asOf,
        CancellationToken cancellationToken = default);
}
