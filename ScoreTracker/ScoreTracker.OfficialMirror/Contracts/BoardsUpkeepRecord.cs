namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record BoardsUpkeepRecord(int Renames, int MissingCharts, int RunsToFinish, BoardsReadRecord? LastRead);

[ExcludeFromCodeCoverage]
public sealed record BoardsReadRecord(DateTimeOffset StartedAt, DateTimeOffset? CompletedAt, bool Failed);
