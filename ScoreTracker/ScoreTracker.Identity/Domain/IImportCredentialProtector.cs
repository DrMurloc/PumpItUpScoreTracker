namespace ScoreTracker.Identity.Domain;

internal interface IImportCredentialProtector
{
    Task<(Guid KeyId, string Ciphertext)> Protect(Guid userId, string username, string password,
        CancellationToken cancellationToken = default);

    Task<(string Username, string Password)> Unprotect(Guid userId, Guid keyId, string ciphertext,
        CancellationToken cancellationToken = default);
}
