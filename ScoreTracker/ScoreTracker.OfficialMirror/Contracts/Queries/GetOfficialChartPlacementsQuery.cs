using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialChartPlacementsQuery(
    MixEnum Mix,
    Guid UserId,
    IReadOnlyList<GetOfficialChartPlacementsQuery.ChartScore> Scores)
    : IQuery<IReadOnlyDictionary<Guid, OfficialPlacementEstimate>>
{
    [ExcludeFromCodeCoverage]
    public sealed record ChartScore(Guid ChartId, int Score);
}
