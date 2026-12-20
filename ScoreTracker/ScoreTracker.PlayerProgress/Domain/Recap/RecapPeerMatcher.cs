namespace ScoreTracker.PlayerProgress.Domain.Recap;

internal static class RecapPeerMatcher
{
    public const double CompetitiveRange = .25;

    public const double CommunityCompetitiveRange = .5;

    internal sealed record Candidate(Guid UserId, double CompetitiveLevel, IReadOnlySet<Guid> Top50ChartIds);

    public static IReadOnlyList<(Candidate Candidate, int Overlap)> PickPeers(IReadOnlySet<Guid> myTop50,
        double myCompetitiveLevel, IEnumerable<Candidate> pool, int count = 3)
    {
        return pool
            .Select(c => (Candidate: c, Overlap: c.Top50ChartIds.Count(myTop50.Contains)))
            .OrderByDescending(x => x.Overlap)
            .ThenBy(x => Math.Abs(x.Candidate.CompetitiveLevel - myCompetitiveLevel))
            .ThenBy(x => x.Candidate.UserId)
            .Take(count)
            .ToArray();
    }
}
