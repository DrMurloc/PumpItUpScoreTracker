namespace ScoreTracker.Domain.Models;

public enum PeerSourceKind
{
    Rivals,
    CompetitiveLevel,
    Pumbility,
    Community
}

public sealed record PeerStandingSource(
    PeerSourceKind Kind,
    Guid? CommunityId,
    string? CommunityName,
    bool IsRegional,
    bool IsWorld,
    int Members,
    int Passed,
    int Better,
    int FromOfficialBoard)
{
    public int Place => Better + 1;

    public int Of => Passed + 1;

    public int NotPassed => Members - Passed;
}

public sealed record PeerStanding(
    int PeerCount,
    int Passed,
    int Better,
    int PerfectGames,
    int Broke,
    IReadOnlyList<PeerStandingSource> Sources,
    DateTimeOffset? OfficialAsOf)
{
    public bool HasCohort => Passed > 0;

    public int Cohort => Passed + 1;

    public int Place => Better + 1;

    public double? Percentile => HasCohort ? (Cohort - Better) / (double)Cohort : null;

    public int NotPassed => PeerCount - Passed;

    public bool IsFirst => HasCohort && Better == 0;

    public static PeerStanding NoCohort(int peerCount, int broke, IReadOnlyList<PeerStandingSource> sources) =>
        new(peerCount, 0, 0, 0, broke, sources, null);
}
