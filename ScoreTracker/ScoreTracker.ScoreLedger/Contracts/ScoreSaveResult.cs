namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public readonly record struct ScoreSaveResult(Guid ChartId, ScoreSaveChange Change, int? UpscoredFrom = null);

public enum ScoreSaveChange
{
    None = 0,
    NewPass,
    Upscore
}
