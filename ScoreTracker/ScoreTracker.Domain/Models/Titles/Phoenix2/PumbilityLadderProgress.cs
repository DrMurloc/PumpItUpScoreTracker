using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Domain.Models.Titles.Phoenix2;

public static class PumbilityLadderProgress
{
    public static (double Singles, double Doubles, double Total) Pools(MixEnum mix, IDictionary<Guid, Chart> charts,
        IEnumerable<RecordedPhoenixScore> attempts)
    {
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var singlesType = PumbilityPools.SinglesOn(mix);
        var doublesType = PumbilityPools.DoublesOn(mix);
        var contributions = attempts
            .Where(a => a.Score != null && charts.TryGetValue(a.ChartId, out var chart) && !chart.IsGhost)
            .Select(a => (charts[a.ChartId].Type, Value: scoring.GetScore(charts[a.ChartId].Type,
                charts[a.ChartId].Level, a.Score!.Value, a.Plate ?? PhoenixPlate.RoughGame, a.IsBroken)))
            .ToArray();
        var singles = contributions.Where(c => c.Type == singlesType)
            .Select(c => c.Value).OrderByDescending(v => v).Take(50).Sum();
        var doubles = contributions.Where(c => c.Type == doublesType)
            .Select(c => c.Value).OrderByDescending(v => v).Take(50).Sum();
        var total = contributions
            .Select(c => c.Value).OrderByDescending(v => v).Take(50).Sum();
        return (singles, doubles, total);
    }

    public static void Apply(MixEnum mix, IEnumerable<PhoenixTitleProgress> progress, IDictionary<Guid, Chart> charts,
        IEnumerable<RecordedPhoenixScore> attempts)
    {
        var (singles, doubles, total) = Pools(mix, charts, attempts);
        foreach (var title in progress)
            if (title.PhoenixTitle is Phoenix2PumbilityTitle pumbility)
                title.ApplyDirectProgress(pumbility.Pool switch
                {
                    PumbilityPool.Singles => singles,
                    PumbilityPool.Doubles => doubles,
                    _ => total
                });
    }
}
