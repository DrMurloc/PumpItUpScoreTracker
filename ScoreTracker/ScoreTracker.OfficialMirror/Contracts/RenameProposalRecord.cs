namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RenameProposalRecord(int Id, string OldUsername, string? NewUsername, string Verdict,
    string Status, int OldPlacements, int BoardsPresent, int ExactNonPgMatches, int ExactPerfectGames,
    int RunnerUpExactMatches, int SuspiciousAbsences, bool AvatarMatched);
