using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetTierListWithFallbackQuery(Name TierListName, MixEnum Mix = MixEnum.Phoenix)
        : IQuery<TierListResult>
    {
    }
}
