using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record BoardAroundYou(
    IReadOnlyList<LeaderboardRow> Above,
    IReadOnlyList<LeaderboardRow> Below,
    bool SeesYou,
    int? Place,
    PlayerFigures Yours,
    IReadOnlyList<Name> Communities);
