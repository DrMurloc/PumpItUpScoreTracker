using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCommunityTierListQuery(MixEnum Mix) : IQuery<IEnumerable<SongTierListEntry>>
{
}
