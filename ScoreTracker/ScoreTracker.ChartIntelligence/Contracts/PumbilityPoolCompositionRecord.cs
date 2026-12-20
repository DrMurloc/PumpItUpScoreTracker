using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PumbilityPoolBandRecord(string Key, string? Title, double Floor, double? Ceiling, int Players,
    int ChartsPooled, double LevelSum, double LevelPart, double ScorePart, double PlatePart,
    IReadOnlyDictionary<PhoenixLetterGrade, int> GradeCounts)
{
    public double Total => LevelPart + ScorePart + PlatePart;
    public double AverageLevel => ChartsPooled == 0 ? 0 : LevelSum / ChartsPooled;
}

[ExcludeFromCodeCoverage]
public sealed record PumbilityPoolCompositionRecord(MixEnum Mix, DateTimeOffset ComputedAt, int PoolsCounted,
    IReadOnlyList<PumbilityPoolBandRecord> Bands)
{
    public const int MinimumPlayersToDraw = 5;

    public const int EarlyDaysPools = 100;

    public IEnumerable<PumbilityPoolBandRecord> Drawable => Bands.Where(b => b.Players >= MinimumPlayersToDraw);
}
