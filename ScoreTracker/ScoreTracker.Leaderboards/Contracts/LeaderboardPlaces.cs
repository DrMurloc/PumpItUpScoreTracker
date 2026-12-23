namespace ScoreTracker.Leaderboards.Contracts;

public static class LeaderboardPlaces
{
    private const int DecimalsCompared = 6;

    public static double Compared(double figure)
    {
        return Math.Round(figure, DecimalsCompared);
    }
}
