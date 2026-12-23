namespace ScoreTracker.Leaderboards.Domain;

[ExcludeFromCodeCoverage]
internal sealed record PlayerNumber(PlayerNumberKind Kind, double Value, int? Count = null, Guid? ChartId = null);
