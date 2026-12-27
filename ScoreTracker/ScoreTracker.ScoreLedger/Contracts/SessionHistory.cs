namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SessionHistory(
    IReadOnlyList<SessionHistory.Session> Sessions,
    SessionHistory.Session? BeforeSessions = null,
    DateTimeOffset? PlaysCountSince = null)
{
    public static readonly SessionHistory Empty = new(Array.Empty<Session>());

    [ExcludeFromCodeCoverage]
    public sealed record Session(RecentSessionsPage.SessionGroup Group, string? GameTag, SessionSums Sums);

    [ExcludeFromCodeCoverage]
    public sealed record SessionSums(
        int Arrows,
        int Perfects,
        TimeSpan TimePlayed,
        int Plays,
        int NewDays,
        int PerfectGames);
}
