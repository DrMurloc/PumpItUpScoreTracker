namespace ScoreTracker.Domain.Services;

public static class ScoreAgePolicy
{
    public const double AgeGraceDays = 30;
    public const double AgeOutlierStdDevs = 1.0;
    private const double DiminishHalfLifeDays = 180;
    private const double MinAgeWeight = 0.1;

    public static IReadOnlyDictionary<Guid, double> AgeOutlierWeights(
        IEnumerable<(Guid Key, DateTimeOffset RecordedDate)> scores, DateTimeOffset now)
    {
        var ages = scores
            .ToDictionary(s => s.Key, s => Math.Max(0, (now - s.RecordedDate).TotalDays));
        if (!ages.Any()) return new Dictionary<Guid, double>();
        var threshold = Math.Max(AgeGraceDays,
            ages.Values.Average() + AgeOutlierStdDevs * TierListProcessor.StdDev(ages.Values, false));
        return ages.ToDictionary(kv => kv.Key, kv => kv.Value <= threshold
            ? 1.0
            : Math.Max(MinAgeWeight, Math.Pow(0.5, (kv.Value - threshold) / DiminishHalfLifeDays)));
    }
}
