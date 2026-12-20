using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Domain.Services;

public sealed record CohortArchetypeSpread(
    int Holders,
    IReadOnlyDictionary<RecapPlayerType, int> HoldersByArchetype)
{
    public static CohortArchetypeSpread Empty { get; } = new(0, Empties());

    private static Dictionary<RecapPlayerType, int> Empties()
    {
        return Enum.GetValues<RecapPlayerType>().ToDictionary(type => type, _ => 0);
    }

    public static CohortArchetypeSpread Of(PeerPoolSummary summary, MixEnum mix)
    {
        var counts = Empties();
        var holders = 0;
        foreach (var peer in summary.Peers)
        {
            if (!summary.AveragesByPeer.TryGetValue(peer, out var average)) continue;
            if (!summary.Pools.TryGetValue(peer, out var pool) ||
                pool.Count < RecapPlayerTypeCalculator.MinimumScores) continue;
            counts[RecapPlayerTypeCalculator.FromAverage(average, mix)]++;
            holders++;
        }

        return new CohortArchetypeSpread(holders, counts);
    }
}

public sealed record ArchetypeSpread(
    int Holders,
    IReadOnlyDictionary<RecapPlayerType, int> HoldersByArchetype,
    double? MyAverage,
    RecapPlayerType? Mine)
{
    public static ArchetypeSpread Empty { get; } =
        new(0, CohortArchetypeSpread.Empty.HoldersByArchetype, null, null);

    public int StandingWithMe => Mine is { } mine ? HoldersByArchetype.GetValueOrDefault(mine) : 0;

    public double? Ahead { get; init; }

    public double ShareOf(RecapPlayerType type)
    {
        return Holders == 0 ? 0 : (double)HoldersByArchetype.GetValueOrDefault(type) / Holders;
    }

    public static ArchetypeSpread Of(CohortArchetypeSpread cohort, IReadOnlyCollection<int> myScores,
        MixEnum mix)
    {
        var mine = myScores.Count >= RecapPlayerTypeCalculator.MinimumScores
            ? myScores.Average()
            : (double?)null;
        return new ArchetypeSpread(cohort.Holders, cohort.HoldersByArchetype, mine,
            mine is { } average ? RecapPlayerTypeCalculator.FromAverage(average, mix) : null)
        {
            Ahead = mine is { } own && cohort.Holders > 0 ? AheadOf(cohort, own, mix) : null
        };
    }

    private static double AheadOf(CohortArchetypeSpread cohort, double average, MixEnum mix)
    {
        var mine = RecapPlayerTypeCalculator.FromAverage(average, mix);
        var below = Enum.GetValues<RecapPlayerType>().Where(type => type < mine)
            .Sum(type => cohort.HoldersByArchetype.GetValueOrDefault(type));
        var floor = RecapPlayerTypeCalculator.FloorFor(mine, mix);
        var ceiling = mine == RecapPlayerType.Perfectionist
            ? null
            : RecapPlayerTypeCalculator.FloorFor(mine + 1, mix);

        var within = floor is { } from && ceiling is { } to && to > from
            ? Math.Clamp((average - from) / (to - from), 0, 1)
            : 0.5;
        var at = (below + within * cohort.HoldersByArchetype.GetValueOrDefault(mine)) / cohort.Holders;
        return Math.Clamp(at, 0.005, 0.995);
    }
}
