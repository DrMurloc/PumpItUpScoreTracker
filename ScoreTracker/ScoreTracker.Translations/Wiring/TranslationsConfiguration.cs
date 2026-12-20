namespace ScoreTracker.Translations.Wiring;

public sealed class TranslationsConfiguration
{
    public const string SectionName = "Translations";

    public string PivotModelId { get; set; } = "claude-sonnet-5";

    public string FanOutModelId { get; set; } = "claude-sonnet-5";

    public decimal MonthlyCeilingUsd { get; set; } = 30m;

    public int NightlyCount { get; set; } = 50;

    public decimal InputPerMillionUsd { get; set; } = 1.5m;

    public decimal OutputPerMillionUsd { get; set; } = 7.5m;

    public decimal EstimatedCostPerTextUsd { get; set; } = 0.016m;
}
