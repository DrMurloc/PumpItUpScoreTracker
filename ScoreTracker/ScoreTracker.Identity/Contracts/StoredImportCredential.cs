namespace ScoreTracker.Identity.Contracts;

[ExcludeFromCodeCoverage]
public sealed record StoredImportCredential(Guid KeyId, string Ciphertext);
