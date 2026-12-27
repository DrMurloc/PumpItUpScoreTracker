namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RankedAWeekAgoRecord(Guid UserId, int Place, int PlaceAWeekAgo, double Rose);
