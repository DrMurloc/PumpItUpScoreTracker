using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ImportAttemptRecord(
    Guid Id,
    MixEnum Mix,
    ImportKind Kind,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    ImportOutcome? Outcome,
    Guid? SessionId,
    int? ScoreCount)
{
    public TimeSpan? Duration => FinishedAt - StartedAt;

    public bool NeverFinished => FinishedAt is null;
}
