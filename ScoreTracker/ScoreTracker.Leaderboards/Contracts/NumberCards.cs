namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record NumberCard(LeaderboardKind Number, IReadOnlyList<LeaderboardRow> First, int LeftOut,
    LeaderboardRow? You);

[ExcludeFromCodeCoverage]
public sealed record NumberCards(LeaderboardsSummary Summary, IReadOnlyList<NumberCard> Cards);
