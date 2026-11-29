namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterChartPage(
        string ExternalKey,
        IReadOnlyList<string> SkillSummary,
        int SegmentCount,
        IReadOnlyDictionary<string, int> SegmentSkillCounts,
        IReadOnlyDictionary<string, int> RareSkillCounts,
        IReadOnlyList<string> LastSegmentSkills,
        bool LastSegmentIsPeak,
        decimal? Nps,
        string? NotetypeBpmSummary,
        string? SordChartLevel,
        int TapRows = 0,
        int HoldRows = 0,
        int HoldTickSum = 0,
        PiuCenterCrux? Crux = null,
        StanceProfile? Stance = null,
        string? Pack = null,
        decimal ChartSpanSeconds = 0);

    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterCrux(
        decimal Level,
        decimal? Peakiness,
        decimal Position,
        decimal Duration,
        decimal? Enps,
        IReadOnlyList<string> Badges);
}
