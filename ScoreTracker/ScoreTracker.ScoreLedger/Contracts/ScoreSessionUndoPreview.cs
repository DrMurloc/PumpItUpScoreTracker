namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ScoreSessionUndoPreview(
    ScoreSessionRecord Session,
    int ChartsRestored,
    int ChartsRemoved,
    int PlaysRemoved);
