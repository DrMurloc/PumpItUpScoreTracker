using System.Text.RegularExpressions;

namespace ScoreTracker.Operations.Contracts;

public sealed partial record RunRecord(Guid Id, string Name, RunKind Kind, DateTimeOffset BeganAt, DateTimeOffset? EndedAt, RunOutcome? Outcome, int Times,
    TimeSpan? Longest, IReadOnlyList<RunErrorRecord> Errors, int MoreCrashes, int MoreWentOn)
{
    public RunErrorRecord? WhatStoppedIt => Errors.FirstOrDefault(error => !error.WentOn);

    public bool CrashedOnTheDatabase => Outcome == RunOutcome.Crashed && WhatStoppedIt is { } error && (ATimeout().IsMatch($"{error.Kind}: {error.Message}") || ATimeoutInside().IsMatch(error.Where));

    public bool Broke => Outcome is RunOutcome.Crashed or RunOutcome.CutShort;

    [GeneratedRegex(@"^(Microsoft\.Data\.SqlClient\.SqlException|System\.ComponentModel\.Win32Exception): Execution Timeout Expired")]
    private static partial Regex ATimeout();

    [GeneratedRegex(@"---> Microsoft\.Data\.SqlClient\.SqlException( \(0x[0-9A-Fa-f]+\))?: Execution Timeout Expired")]
    private static partial Regex ATimeoutInside();
}
