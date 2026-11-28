namespace ScoreTracker.ScoreLedger.Contracts;

public enum ScoreSessionUndoOutcome
{
    Undone,

    NotFound,

    TooOld
}

[ExcludeFromCodeCoverage]
public sealed record ScoreSessionUndoResult(
    ScoreSessionUndoOutcome Outcome,
    int ChartsRestored = 0,
    int ChartsRemoved = 0);
