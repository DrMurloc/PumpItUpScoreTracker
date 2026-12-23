namespace ScoreTracker.Leaderboards.Contracts;

public enum Certainty
{
    Exact,
    AtLeast,
    About
}

public static class LeaderboardCertainty
{
    public static Certainty HowSure(this LeaderboardKind board)
    {
        return board switch
        {
            LeaderboardKind.LongestStreak => Certainty.About,
            LeaderboardKind.ArrowsPressed or LeaderboardKind.TimePlayed or LeaderboardKind.Plays
                or LeaderboardKind.DaysPlayed or LeaderboardKind.Perfects or LeaderboardKind.Bads
                or LeaderboardKind.Misses or LeaderboardKind.RoughGames or LeaderboardKind.StageBreaks
                or LeaderboardKind.MostTries => Certainty.AtLeast,
            _ => Certainty.Exact
        };
    }
}
