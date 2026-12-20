using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterChartListing(
        string ExternalKey,
        ChartType Type,
        int Level,
        string Pack,
        string Variant,
        IReadOnlyList<string> TopSkills,
        decimal Nps,
        string BpmInfo,
        decimal SustainTime,
        decimal TimeUnderTension);
}
