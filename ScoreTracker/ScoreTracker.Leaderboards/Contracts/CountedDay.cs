namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CountedDay(DateOnly Day, bool IsLive, CountedEntry Entry);
