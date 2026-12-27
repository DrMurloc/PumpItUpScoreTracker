namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SessionGainsRecord(
    Guid UserId,
    Guid SessionId,
    int Titles,
    int FoldersCleared,
    int LevelsReached,
    double Pumbility,
    double SinglesPumbility,
    double DoublesPumbility);
