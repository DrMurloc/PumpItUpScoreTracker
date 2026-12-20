namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ImportCheckStartResult(ImportCheckStartOutcome Outcome, int DeepScansLeft = 0,
    TimeSpan? RetryAfter = null);

public enum ImportCheckStartOutcome
{
    Started,
    CredentialUnlockFailed,
    InvalidCredentials,
    AlreadyRunning,

    NoDeepScansLeft,

    DeepScanQueueFull,

    CoolingDown
}
