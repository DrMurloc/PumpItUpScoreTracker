using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record ChartRecommendation(Name Category, Guid ChartId, string Explanation, string ChartDetails = "",
        Guid? SeedChartId = null, double? SeedPeerRanking = null, bool SeedIsFallback = false,
        bool DrawnFromMore = false)
    {
    }
}
