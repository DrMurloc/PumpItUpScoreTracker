namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record BoardInBrief(LeaderboardKind Board, int Players, LeaderboardRow Leader, LeaderboardRow? You);

[ExcludeFromCodeCoverage]
public sealed record Climb(LeaderboardKind Board, LeaderboardRow Row, int PlacesGained);

[ExcludeFromCodeCoverage]
public sealed record EveryoneTogether(double ArrowsPressed, TimeSpan TimePlayed, int Plays, int PerfectGames);

[ExcludeFromCodeCoverage]
public sealed record LeaderboardsOverview(LeaderboardsSummary Summary, IReadOnlyList<BoardInBrief> Boards,
    IReadOnlyList<Climb> Climbing, EveryoneTogether Together);
