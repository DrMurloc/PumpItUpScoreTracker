namespace ScoreTracker.OfficialMirror.Domain;

internal static class SweepRuns
{
    public static readonly TimeSpan HeartbeatWindow = TimeSpan.FromMinutes(15);

    public const string HighlightsStage = "Highlights";

    public static readonly TimeSpan WeekSpacing = TimeSpan.FromDays(6);

    public static bool HasStopped(SnapshotRun run, DateTimeOffset now) => run.CompletedAt == null && (run.Error != null || run.LastProgressAt < now - HeartbeatWindow);

    public static SnapshotRun? NextToFinish(IEnumerable<SnapshotRun> unfinished, SnapshotRun? latestFinished,
        DateTimeOffset now) =>
        unfinished
            .Where(run => HasStopped(run, now)
                          && run.Stage == HighlightsStage
                          && (latestFinished == null ||
                              run.StartedAt >= latestFinished.StartedAt + WeekSpacing))
            .OrderBy(run => run.StartedAt)
            .FirstOrDefault();
}
