namespace ScoreTracker.Identity.Domain;

internal interface IImportCredentialKeyStore
{
    Task Save(Guid keyId, Guid userId, byte[] wrappedDataKey, DateTimeOffset createdAt,
        CancellationToken cancellationToken = default);

    Task<byte[]?> GetWrappedKey(Guid keyId, Guid userId, CancellationToken cancellationToken = default);

    Task Delete(Guid keyId, Guid userId, CancellationToken cancellationToken = default);

    Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default);

    Task DeleteAll(CancellationToken cancellationToken = default);
}
