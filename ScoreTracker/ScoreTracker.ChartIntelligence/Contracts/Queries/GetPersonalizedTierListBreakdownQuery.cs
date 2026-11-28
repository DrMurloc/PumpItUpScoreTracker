using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetPersonalizedTierListBreakdownQuery(ChartType ChartType, DifficultyLevel Level,
        Name Lens, Guid? UserId = null, MixEnum Mix = MixEnum.Phoenix)
        : IQuery<PersonalizedTierListBreakdown>
    {
    }
}
