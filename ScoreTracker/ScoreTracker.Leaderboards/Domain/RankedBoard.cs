using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Leaderboards.Domain;

[ExcludeFromCodeCoverage]
internal sealed record RankedBoard(LeaderboardKind Board, IReadOnlyList<LeaderboardRow> Rows);
