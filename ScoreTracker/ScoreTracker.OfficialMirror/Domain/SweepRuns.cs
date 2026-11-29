namespace ScoreTracker.OfficialMirror.Domain;

internal static class SweepRuns
{
    public static readonly TimeSpan HeartbeatWindow = TimeSpan.FromMinutes(15);

    public const string HighlightsStage = "Highlights";

    public static readonly TimeSpan WeekSpacing = TimeSpan.FromDays(6);

    public static SnapshotRun? NextToFinish(IEnumerable<SnapshotRun> unfinished, SnapshotRun? latestFinished,
        DateTimeOffset now) =>
        unfinished
            .Where(run => run.CompletedAt == null
                          && run.Stage == HighlightsStage
                          && (run.Error != null || run.LastProgressAt < now - HeartbeatWindow)
                          && (latestFinished == null ||
                              run.StartedAt >= latestFinished.StartedAt + WeekSpacing))
            .OrderBy(run => run.StartedAt)
            .FirstOrDefault();
}
