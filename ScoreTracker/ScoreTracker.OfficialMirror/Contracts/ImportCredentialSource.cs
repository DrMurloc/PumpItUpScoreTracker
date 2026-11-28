using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public abstract record ImportCredentialSource;

[ExcludeFromCodeCoverage]
public sealed record TypedCredentialSource(RedactedString Username, RedactedString Password) : ImportCredentialSource;

[ExcludeFromCodeCoverage]
public sealed record StoredCredentialSource(Guid KeyId, string Ciphertext) : ImportCredentialSource;
