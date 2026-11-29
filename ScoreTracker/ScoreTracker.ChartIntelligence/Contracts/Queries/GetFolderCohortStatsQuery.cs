using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetFolderCohortStatsQuery(MixEnum Mix, ChartType ChartType, int Level,
        double CompetitiveLevel, int PassCount) : IQuery<FolderCohortSummaryRecord?>;
}
