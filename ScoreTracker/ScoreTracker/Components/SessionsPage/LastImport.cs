using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record LastImport(MixEnum Mix)
{
    public ImportAttemptRecord? Run { get; init; }

    public string? Card { get; init; }

    public string? NextCard { get; init; }

    public bool IsRunning { get; init; }

    public Guid? SessionStillOpen => IsRunning && Run is { FinishedAt: null } run ? run.SessionId : null;
}
