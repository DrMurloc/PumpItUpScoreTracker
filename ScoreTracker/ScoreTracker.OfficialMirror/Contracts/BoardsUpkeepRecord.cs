namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record BoardsUpkeepRecord(int Renames, int MissingCharts, int RunsToFinish, BoardsReadRecord? LastRead)
{
    public ImportsTodayRecord Today { get; init; } = new(0, 0);
}

[ExcludeFromCodeCoverage]
public sealed record ImportsTodayRecord(int Ended, int FailedOnPiuGame);

[ExcludeFromCodeCoverage]
public sealed record BoardsReadRecord(DateTimeOffset StartedAt, DateTimeOffset? CompletedAt, bool Failed);
