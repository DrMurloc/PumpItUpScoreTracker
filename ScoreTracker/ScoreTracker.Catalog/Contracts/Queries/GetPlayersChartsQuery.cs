using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayersChartsQuery(IReadOnlyCollection<MixEnum> Mixes, Guid UserId) : IQuery<PlayersCharts>
{
    public GetPlayersChartsQuery(MixEnum mix, Guid userId) : this([mix], userId)
    {
    }
}
