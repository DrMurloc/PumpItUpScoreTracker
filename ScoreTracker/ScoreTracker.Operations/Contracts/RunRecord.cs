namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RunRecord(Guid Id, string Name, RunKind Kind, DateTimeOffset BeganAt, DateTimeOffset? EndedAt, RunOutcome? Outcome, int Times,
    TimeSpan? Longest, IReadOnlyList<RunErrorRecord> Errors, int MoreCrashes, int MoreWentOn)
{
    public bool Broke => Outcome is RunOutcome.Crashed or RunOutcome.CutShort;
}
