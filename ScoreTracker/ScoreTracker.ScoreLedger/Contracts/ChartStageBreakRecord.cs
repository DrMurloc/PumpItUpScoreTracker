namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartStageBreakRecord(int Judged, bool IsNonLifebarBreak, bool IsViewer,
    string? PassPlate = null, string? PassGrade = null, int Misses = 0, bool IsWalkOff = false,
    DateTimeOffset? ViewerPlayedAt = null);

[ExcludeFromCodeCoverage]
public sealed record ChartStageBreaksRecord(IReadOnlyList<ChartStageBreakRecord> Breaks, int Unplaced,
    int FinishedFails = 0);
