using ScoreTracker.Domain.Models;

namespace ScoreTracker.ScoreLedger.Contracts;

public enum ScoreAfterUndo
{
    GoesBack,

    GoesAway,

    Stays
}

[ExcludeFromCodeCoverage]
public sealed record ScoreSessionUndoChange(
    Guid ChartId,
    ScoreAfterUndo After,
    RecordedPhoenixScore? Now,
    RecordedPhoenixScore? Then);
