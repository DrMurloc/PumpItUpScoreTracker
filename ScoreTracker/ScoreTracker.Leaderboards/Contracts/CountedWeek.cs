namespace ScoreTracker.Leaderboards.Contracts;

public sealed record CountedWeek(DateOnly Week, bool IsLive, int Played, IReadOnlyList<CountedEntry> Counted)
{
    public const int CountedEachWeek = 4;

    public double Sum => Counted.Sum(entry => entry.Value);
}
