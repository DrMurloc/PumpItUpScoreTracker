using ScoreTracker.Domain.Models;

namespace ScoreTracker.Rivals.Domain;

internal static class PeerStandingCalculator
{
    public const int PerfectGame = 1_000_000;

    public sealed record PeerPass(PeerVoice PlayerKey, int Score, bool FromOfficialBoard);

    public sealed record SourceMembers(
        PeerSourceKind Kind,
        Guid? CommunityId,
        string? CommunityName,
        bool IsRegional,
        bool IsWorld,
        IReadOnlySet<PeerVoice> Members);

    public static PeerStanding Compute(int subjectScore, IReadOnlyCollection<PeerPass> passes,
        IReadOnlySet<PeerVoice> brokenKeys, IReadOnlyList<SourceMembers> sources, IReadOnlySet<PeerVoice> union,
        DateTimeOffset? officialAsOf)
    {
        var best = BestOf(passes, union);

        var passed = best.Count;
        var better = best.Values.Count(p => p.Score > subjectScore);
        var perfectGames = best.Values.Count(p => p.Score == PerfectGame);
        var broke = brokenKeys.Count(k => union.Contains(k) && !best.ContainsKey(k));
        var boardRows = best.Values.Any(p => p.FromOfficialBoard);

        var lines = sources.Select(source =>
        {
            var sourcePassed = 0;
            var sourceBetter = 0;
            var fromBoard = 0;
            foreach (var member in source.Members)
            {
                if (!best.TryGetValue(member, out var pass)) continue;
                sourcePassed++;
                if (pass.Score > subjectScore) sourceBetter++;
                if (pass.FromOfficialBoard) fromBoard++;
            }

            return new PeerStandingSource(source.Kind, source.CommunityId, source.CommunityName, source.IsRegional,
                source.IsWorld, source.Members.Count, sourcePassed, sourceBetter, fromBoard);
        }).ToArray();

        return passed == 0
            ? PeerStanding.NoCohort(union.Count, broke, lines)
            : new PeerStanding(union.Count, passed, better, perfectGames, broke, lines,
                boardRows ? officialAsOf : null);
    }

    public static Dictionary<PeerVoice, PeerPass> BestOf(IReadOnlyCollection<PeerPass> passes,
        IReadOnlySet<PeerVoice> union)
    {
        var best = new Dictionary<PeerVoice, PeerPass>();
        foreach (var pass in passes)
        {
            if (!union.Contains(pass.PlayerKey)) continue;
            if (!best.TryGetValue(pass.PlayerKey, out var existing) || pass.Score > existing.Score)
                best[pass.PlayerKey] = pass;
        }

        return best;
    }
}
