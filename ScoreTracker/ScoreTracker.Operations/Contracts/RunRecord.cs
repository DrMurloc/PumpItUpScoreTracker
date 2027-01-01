namespace ScoreTracker.Operations.Contracts;

public sealed record RunRecord(Guid Id, string Name, RunKind Kind, DateTimeOffset BeganAt, DateTimeOffset? EndedAt, RunOutcome? Outcome, int Times,
    TimeSpan? Longest, IReadOnlyList<RunErrorRecord> Errors, int MoreCrashes, int MoreWentOn)
{
    private const string ATimeout = "Execution Timeout Expired";

    public RunErrorRecord? WhatStoppedIt => Errors.FirstOrDefault(error => !error.WentOn);

    public bool CrashedOnTheDatabase => Outcome == RunOutcome.Crashed && WhatStoppedIt is { } error &&
                                        (error.Message.Contains(ATimeout, StringComparison.Ordinal) || error.Where.Contains(ATimeout, StringComparison.Ordinal));

    public bool Broke => Outcome is RunOutcome.Crashed or RunOutcome.CutShort;
}
