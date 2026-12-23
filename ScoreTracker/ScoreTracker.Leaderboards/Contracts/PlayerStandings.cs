namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayerPlace(LeaderboardKind Board, int? Place, int Players, double Figure, double? Yours = null);

[ExcludeFromCodeCoverage]
public sealed record PlayerInNumbers(NumberFigures Figures, IReadOnlyList<PlayerPlace> Numbers);

[ExcludeFromCodeCoverage]
public sealed record PlayerStandings(IReadOnlyList<PlayerPlace> Boards, PlayerInNumbers? InNumbers);
