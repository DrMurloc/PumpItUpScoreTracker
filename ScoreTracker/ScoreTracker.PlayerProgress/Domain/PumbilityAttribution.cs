namespace ScoreTracker.PlayerProgress.Domain;

internal static class PumbilityAttribution
{
    internal sealed record Priced(Guid ChartId, double? Old, double New);

    public static IReadOnlyDictionary<Guid, double> GainsPerChart(IReadOnlyList<Priced> priced, int poolSize)
    {
        var newPool = priced.OrderByDescending(p => p.New).Take(poolSize).ToArray();
        var oldPool = priced.Where(p => p.Old != null)
            .OrderByDescending(p => p.Old!.Value)
            .Take(poolSize)
            .ToArray();
        var heldBefore = oldPool.Select(p => p.ChartId).ToHashSet();
        var heldAfter = newPool.Select(p => p.ChartId).ToHashSet();

        var gains = new Dictionary<Guid, double>();

        foreach (var held in newPool.Where(p => heldBefore.Contains(p.ChartId)))
            Record(gains, held.ChartId, held.New - held.Old!.Value);

        var entrants = newPool.Where(p => !heldBefore.Contains(p.ChartId))
            .OrderByDescending(p => p.New)
            .ToArray();
        var leavers = oldPool.Where(p => !heldAfter.Contains(p.ChartId))
            .OrderBy(p => p.Old!.Value)
            .ToArray();

        for (var i = 0; i < entrants.Length; i++)
            Record(gains, entrants[i].ChartId,
                i < leavers.Length ? entrants[i].New - leavers[i].Old!.Value : entrants[i].New);

        return gains;
    }

    private static void Record(IDictionary<Guid, double> gains, Guid chartId, double gain)
    {
        if (gain > 0) gains[chartId] = gain;
    }
}
