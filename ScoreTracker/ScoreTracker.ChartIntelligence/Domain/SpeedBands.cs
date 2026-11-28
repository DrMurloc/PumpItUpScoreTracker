using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal static class SpeedBands
{
    public const string ListName = "Speed";

    public const int MinimumBandSize = 4;

    private static readonly TierListCategory[] Ladder =
    {
        TierListCategory.Overrated, TierListCategory.VeryEasy, TierListCategory.Medium,
        TierListCategory.Hard, TierListCategory.VeryHard
    };

    public static IReadOnlyList<SongTierListEntry> Band(IReadOnlyCollection<(Guid ChartId, decimal Nps)> charts)
    {
        if (charts.Count < 2) return Array.Empty<SongTierListEntry>();

        var values = charts.Select(c => (double)c.Nps).ToArray();
        var mean = values.Average();
        var deviation = StandardDeviation(values, mean);
        if (deviation <= 0) return Array.Empty<SongTierListEntry>();

        var indexed = charts
            .Select(c => (c.ChartId, c.Nps, Band: RawBand(((double)c.Nps - mean) / deviation)))
            .ToArray();
        var merged = MergeThinBands(indexed.Select(c => c.Band).ToArray());

        return indexed
            .Select(c => new SongTierListEntry(ListName, c.ChartId, Ladder[merged[c.Band]],
                (int)Math.Round(c.Nps * 100)))
            .ToArray();
    }

    private static int RawBand(double z)
    {
        return z switch
        {
            < -1.5 => 0,
            < -0.5 => 1,
            <= 0.5 => 2,
            <= 1.5 => 3,
            _ => 4
        };
    }

    private static IReadOnlyDictionary<int, int> MergeThinBands(IReadOnlyCollection<int> bands)
    {
        var counts = Enumerable.Range(0, Ladder.Length).ToDictionary(b => b, b => bands.Count(x => x == b));
        var target = Enumerable.Range(0, Ladder.Length).ToDictionary(b => b, b => b);

        var top = Ladder.Length - 1;
        if (counts[top] > 0 && counts[top] < MinimumBandSize)
        {
            var into = Enumerable.Range(0, top).LastOrDefault(b => counts[b] > 0, -1);
            if (into >= 0)
            {
                target[top] = into;
                counts[into] += counts[top];
                counts[top] = 0;
            }
        }

        if (counts[0] > 0 && counts[0] < MinimumBandSize)
        {
            var into = Enumerable.Range(1, top).FirstOrDefault(b => counts[b] > 0, -1);
            if (into >= 0) target[0] = into;
        }

        return target;
    }

    private static double StandardDeviation(IReadOnlyCollection<double> values, double mean)
    {
        return Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / (values.Count - 1));
    }
}
