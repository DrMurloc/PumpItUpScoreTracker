using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Leaderboards.Domain;

[ExcludeFromCodeCoverage]
internal sealed record MondayFigure(Guid UserId, LeaderboardKind Board, double Value);
