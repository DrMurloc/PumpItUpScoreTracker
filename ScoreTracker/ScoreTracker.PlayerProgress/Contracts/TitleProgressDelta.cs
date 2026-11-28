namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record TitleProgressDelta(
    string Title,
    double OldPercent,
    double NewPercent,
    string Scope = "",
    double Current = 0,
    double Required = 0);
