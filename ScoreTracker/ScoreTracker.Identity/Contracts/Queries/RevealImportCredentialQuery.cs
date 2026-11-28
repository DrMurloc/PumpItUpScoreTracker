using MediatR;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record RevealImportCredentialQuery(Guid KeyId, string Ciphertext)
    : IQuery<RevealedImportCredential?>;
