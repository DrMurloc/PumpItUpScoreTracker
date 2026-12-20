using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayersStatsQuery(IEnumerable<Guid> UserIds, MixEnum Mix = MixEnum.Phoenix)
    : IQuery<IEnumerable<PlayerStatsRecord>>
{
}
