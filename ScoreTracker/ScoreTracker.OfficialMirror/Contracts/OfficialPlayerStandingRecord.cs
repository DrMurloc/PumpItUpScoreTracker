namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerStandingRecord(
    string Username,
    int? PumbilityRank,
    int BoardsInTop,
    int NumberOnes,
    int? BestPlace,
    int? SinglesRank,
    int? DoublesRank,
    int? CoOpRank);
