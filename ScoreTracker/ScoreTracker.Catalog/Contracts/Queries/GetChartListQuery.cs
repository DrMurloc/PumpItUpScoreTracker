using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetChartListQuery(IReadOnlyCollection<MixEnum> Mixes, Guid? UserId) : IQuery<ChartListPage>
{
    public GetChartListQuery(MixEnum mix, Guid? userId) : this([mix], userId)
    {
    }

    public string? Text { get; init; }

    public string? Filter { get; init; }

    public IReadOnlyCollection<MixEnum>? FilterIsFrom { get; init; }

    public ChartSearchSort? Sort { get; init; }

    public bool IsTurnedRound { get; init; }

    public int? Page { get; init; } = 1;

    public int PageSize { get; init; } = 24;

    public bool IncludeScoreCounts { get; init; }
}
