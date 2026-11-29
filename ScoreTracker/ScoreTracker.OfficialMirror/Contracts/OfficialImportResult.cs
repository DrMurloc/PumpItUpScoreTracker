namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialImportResult(OfficialImportOutcome Outcome, TimeSpan? RetryAfter = null);

public enum OfficialImportOutcome
{
    Imported,
    GameTagNotFound,
    AlreadyRunning,
    CoolingDown
}
