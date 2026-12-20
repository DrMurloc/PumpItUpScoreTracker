using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetBlendedTierListQuery(ChartType ChartType, DifficultyLevel Level, Name Lens,
        bool Personalized = false, Guid? UserId = null, MixEnum Mix = MixEnum.Phoenix)
        : IQuery<TierListResult>
    {
    }
}
