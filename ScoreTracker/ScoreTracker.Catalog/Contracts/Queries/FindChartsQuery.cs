using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record FindChartsQuery(IReadOnlyCollection<MixEnum> Mixes, string Filter, Guid? UserId) : IQuery<FoundCharts>
{
    public FindChartsQuery(MixEnum mix, string filter, Guid? userId) : this([mix], filter, userId)
    {
    }

    public bool NeedsThePlayer { get; init; }
}
