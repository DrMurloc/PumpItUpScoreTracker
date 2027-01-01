using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartListQuery(IReadOnlyCollection<MixEnum> Mixes, Guid? UserId) : ListQuestion(Mixes, UserId), IQuery<ChartListPage>
{
    public GetChartListQuery(MixEnum mix, Guid? userId) : this([mix], userId)
    {
    }

    public ChartSearchSort? Sort { get; init; }

    public bool IncludeScoreCounts { get; init; }
}
