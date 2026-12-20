using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Services;

public readonly record struct PricedRecord(ChartType Type, double Rating);

public sealed record PoolTypeSplit(int Peers, double SinglesCount, double DoublesCount, double SinglesValue,
    double DoublesValue)
{
    public double Total => SinglesValue + DoublesValue;

    public double Count => SinglesCount + DoublesCount;
}

public static class PumbilityPoolSplit
{
    public static PoolTypeSplit Of(IEnumerable<PricedRecord> records)
    {
        var fifty = records
            .Where(r => r.Rating > 0)
            .OrderByDescending(r => r.Rating)
            .Take(PeerGroup.PumbilityPoolSize)
            .ToArray();
        return new PoolTypeSplit(1,
            fifty.Count(r => r.Type.Category() == ChartTypeCategory.Single),
            fifty.Count(r => r.Type.Category() == ChartTypeCategory.Double),
            fifty.Where(r => r.Type.Category() == ChartTypeCategory.Single).Sum(r => r.Rating),
            fifty.Where(r => r.Type.Category() == ChartTypeCategory.Double).Sum(r => r.Rating));
    }

    public static bool IsFull(PoolTypeSplit split)
    {
        return split.Count >= PeerGroup.PumbilityPoolSize;
    }

    public static PoolTypeSplit? Average(IEnumerable<IEnumerable<PricedRecord>> players)
    {
        var full = players.Select(Of).Where(IsFull).ToArray();
        if (full.Length == 0) return null;
        return new PoolTypeSplit(full.Length,
            full.Average(s => s.SinglesCount),
            full.Average(s => s.DoublesCount),
            full.Average(s => s.SinglesValue),
            full.Average(s => s.DoublesValue));
    }
}
