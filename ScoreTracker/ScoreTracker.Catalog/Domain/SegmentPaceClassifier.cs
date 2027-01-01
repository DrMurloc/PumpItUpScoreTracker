namespace ScoreTracker.Catalog.Domain;

internal static class SegmentPaceClassifier
{
    private const int MinimumFolderSample = 12;
    private const int BurstWindowRows = 8;

    public const string VeryFast = "vf";
    public const string Fast = "f";
    public const string Slow = "s";
    public const string VerySlow = "vs";

    public static IReadOnlyDictionary<Guid, IReadOnlyList<string?>> Paces(IReadOnlyDictionary<Guid, BurstsOfAChart> charts)
    {
        var cutoffsByFolder = charts
            .Where(kv => kv.Value.Meter != null && kv.Value.StepsType != null)
            .GroupBy(kv => (Meter: kv.Value.Meter!.Value, Type: kv.Value.StepsType!))
            .ToDictionary(g => g.Key, g => Cutoffs(g
                .SelectMany(kv => kv.Value.OfItsSegments)
                .Where(b => b != null)
                .Select(b => b!.Value)
                .OrderBy(v => v)
                .ToArray()));

        return charts.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string?>)kv.Value.OfItsSegments.Select(burst =>
            kv.Value is { Meter: { } meter, StepsType: { } type } && cutoffsByFolder[(meter, type)] is { } cutoffs ? PaceOf(burst, cutoffs) : null).ToArray());
    }

    public static BurstsOfAChart Bursts(EnrichedStepChart chart)
    {
        var times = chart.Rows.Select(r => r.Time).ToArray();
        return new BurstsOfAChart(chart.Meter, chart.StepsType, chart.Segments.Select(s => Burst(times, s.Start, s.End)).ToArray());
    }

    internal static decimal? Burst(IReadOnlyList<decimal> orderedRowTimes, decimal start, decimal end)
    {
        var (from, to) = (FirstFrom(start), FirstFrom(end));
        var count = to - from;
        if (count < 2) return null;
        if (count <= BurstWindowRows)
        {
            var span = orderedRowTimes[to - 1] - orderedRowTimes[from];
            return span > 0 ? (count - 1) / span : null;
        }

        decimal best = 0;
        for (var i = from; i + BurstWindowRows <= to; i++)
        {
            var span = orderedRowTimes[i + BurstWindowRows - 1] - orderedRowTimes[i];
            if (span > 0) best = Math.Max(best, (BurstWindowRows - 1) / span);
        }

        return best > 0 ? best : null;

        int FirstFrom(decimal time)
        {
            var (low, high) = (0, orderedRowTimes.Count);
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (orderedRowTimes[middle] < time) low = middle + 1;
                else high = middle;
            }

            return low;
        }
    }

    private static (decimal P10, decimal P25, decimal P75, decimal P90)? Cutoffs(decimal[] sorted)
    {
        if (sorted.Length < MinimumFolderSample) return null;
        return (Rank(sorted, 0.10m), Rank(sorted, 0.25m), Rank(sorted, 0.75m), Rank(sorted, 0.90m));
    }

    private static decimal Rank(decimal[] sorted, decimal percentile)
    {
        var index = (int)Math.Ceiling(percentile * sorted.Length) - 1;
        return sorted[Math.Clamp(index, 0, sorted.Length - 1)];
    }

    private static string? PaceOf(decimal? burst, (decimal P10, decimal P25, decimal P75, decimal P90) cutoffs)
    {
        if (burst == null) return null;
        if (burst > cutoffs.P90) return VeryFast;
        if (burst > cutoffs.P75) return Fast;
        if (burst < cutoffs.P10) return VerySlow;
        if (burst < cutoffs.P25) return Slow;
        return null;
    }
}

[ExcludeFromCodeCoverage]
internal sealed record BurstsOfAChart(int? Meter, string? StepsType, IReadOnlyList<decimal?> OfItsSegments);
