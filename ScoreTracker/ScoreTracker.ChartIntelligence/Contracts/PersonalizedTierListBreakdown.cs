using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record PersonalizedTierListBreakdown(
        IReadOnlyList<BreakdownChartRecord> Charts,
        double CommunityWeight,
        double ProjectionWeight,
        int ProjectedChartCount,
        int FolderChartCount,
        int PeerCount,
        double CompetitiveLevel,
        double CompetitiveWindow,
        double MeanFreshness,
        bool IsProvisionalFallback,
        PeerGroup? Peers = null);

    [ExcludeFromCodeCoverage]
    public sealed record BreakdownChartRecord(
        Guid ChartId,
        TierListCategory CommunityCategory,
        TierListCategory PersonalizedCategory,
        TierListCategory ProjectionCategory,
        PhoenixScore? ProjectedScore);
}
