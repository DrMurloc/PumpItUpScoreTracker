using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Domain.Services;

public sealed record LevelSpreadBand(
    int Level,
    ChartType Type,
    IReadOnlyDictionary<int, int> HoldersByCount,
    int Fewest,
    double FirstQuartile,
    double Median,
    double ThirdQuartile,
    int Most,
    int Holding);

public sealed record CohortLevelSpread(
    int Holders,
    int BoardHolders,
    IReadOnlyList<LevelSpreadBand> Bands,
    IReadOnlyDictionary<int, int> HoldingByLevel)
{
    public static CohortLevelSpread Empty { get; } =
        new(0, 0, Array.Empty<LevelSpreadBand>(), new Dictionary<int, int>());

    public static CohortLevelSpread Of(PeerPoolSummary summary, IReadOnlyDictionary<Guid, Chart> charts)
    {
        var holders = summary.Peers.ToArray();
        var perHolder = holders
            .Select(p => summary.Pools.TryGetValue(p, out var pool)
                ? CountByLevel(pool, charts)
                : new Dictionary<(int Level, ChartType Type), int>())
            .ToArray();

        var holdingByLevel = new Dictionary<int, int>();
        foreach (var counts in perHolder)
        foreach (var level in counts.Keys.Select(key => key.Level).Distinct())
            holdingByLevel[level] = holdingByLevel.GetValueOrDefault(level) + 1;

        var bands = perHolder.SelectMany(counts => counts.Keys).Distinct()
            .Select(key => Band(key.Level, key.Type, perHolder.Select(c => c.GetValueOrDefault(key)).ToArray()))
            .ToArray();
        return new CohortLevelSpread(holders.Length, holders.Count(p => p.IsFromBoard), bands, holdingByLevel);
    }

    internal static Dictionary<(int Level, ChartType Type), int> CountByLevel(IEnumerable<Guid> pool,
        IReadOnlyDictionary<Guid, Chart> charts)
    {
        return pool.Where(charts.ContainsKey)
            .GroupBy(id => ((int)charts[id].Level, charts[id].Type))
            .ToDictionary(g => g.Key, g => g.Count());
    }

    internal static LevelSpreadBand Band(int level, ChartType type, int[] counts)
    {
        Array.Sort(counts);
        return new LevelSpreadBand(level, type, counts.GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count()),
            counts.Length == 0 ? 0 : counts[0],
            Quantile(counts, 0.25),
            Quantile(counts, 0.5),
            Quantile(counts, 0.75),
            counts.Length == 0 ? 0 : counts[^1],
            counts.Count(c => c > 0));
    }

    private static double Quantile(int[] sorted, double q)
    {
        if (sorted.Length == 0) return 0;
        var position = (sorted.Length - 1) * q;
        var below = (int)Math.Floor(position);
        var above = (int)Math.Ceiling(position);
        return sorted[below] + (sorted[above] - sorted[below]) * (position - below);
    }
}

public sealed record LevelSpreadColumn(
    int Level,
    ChartType Type,
    IReadOnlyDictionary<int, int> PeersByCount,
    int Fewest,
    double FirstQuartile,
    double Median,
    double ThirdQuartile,
    int Most,
    int Holding,
    int Mine,
    int PeersBelowMine,
    int PeersLevelWithMine);

public sealed record PeerLevelSpread(int Peers, int BoardPeers, IReadOnlyList<LevelSpreadColumn> Columns)
{
    public const int ColumnShare = 50;

    public static PeerLevelSpread Empty { get; } = new(0, 0, Array.Empty<LevelSpreadColumn>());

    public static PeerLevelSpread Of(CohortLevelSpread cohort, IReadOnlyDictionary<Guid, Chart> charts,
        IEnumerable<Guid> mine)
    {
        var myCounts = CohortLevelSpread.CountByLevel(mine, charts);
        var bands = cohort.Bands.ToDictionary(band => (band.Level, band.Type));

        var types = bands.Keys.Select(key => key.Type).Concat(myCounts.Keys.Select(key => key.Type))
            .Distinct().OrderBy(type => type).ToArray();
        var shown = cohort.HoldingByLevel.Where(kv => kv.Value * ColumnShare >= cohort.Holders)
            .Select(kv => kv.Key)
            .Concat(myCounts.Keys.Select(key => key.Level))
            .ToArray();
        if (shown.Length == 0 || types.Length == 0)
            return new PeerLevelSpread(cohort.Holders, cohort.BoardHolders, Array.Empty<LevelSpreadColumn>());

        var lowest = shown.Min();
        var columns = Enumerable.Range(lowest, shown.Max() - lowest + 1)
            .SelectMany(level => types.Select(type => Column(level, type, bands.GetValueOrDefault((level, type)),
                cohort.Holders, myCounts.GetValueOrDefault((level, type)))))
            .ToArray();
        return new PeerLevelSpread(cohort.Holders, cohort.BoardHolders, columns);
    }

    public static PeerLevelSpread Of(PeerPoolSummary summary, IReadOnlyDictionary<Guid, Chart> charts,
        IEnumerable<Guid> mine)
    {
        return Of(CohortLevelSpread.Of(summary, charts), charts, mine);
    }

    private static LevelSpreadColumn Column(int level, ChartType type, LevelSpreadBand? band, int holders, int mine)
    {
        band ??= CohortLevelSpread.Band(level, type, new int[holders]);
        return new LevelSpreadColumn(level, type, band.HoldersByCount, band.Fewest, band.FirstQuartile,
            band.Median, band.ThirdQuartile, band.Most, band.Holding, mine,
            band.HoldersByCount.Where(kv => kv.Key < mine).Sum(kv => kv.Value),
            band.HoldersByCount.GetValueOrDefault(mine));
    }
}
