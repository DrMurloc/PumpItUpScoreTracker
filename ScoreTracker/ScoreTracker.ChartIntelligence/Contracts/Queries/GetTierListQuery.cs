using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetTierListQuery(Name TierListName, MixEnum Mix = MixEnum.Phoenix)
        : IQuery<IEnumerable<SongTierListEntry>>
    {
    }
}
