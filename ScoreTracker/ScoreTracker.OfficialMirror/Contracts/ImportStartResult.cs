namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ImportStartResult(ImportStartOutcome Outcome, TimeSpan? RetryAfter = null);

public enum ImportStartOutcome
{
    Started,
    CredentialUnlockFailed,
    InvalidCredentials,

    AlreadyRunning,

    CoolingDown
}
