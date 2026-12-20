using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record ProjectPumbilityGainsQuery(Guid UserId, MixEnum Mix = MixEnum.Phoenix,
        ChartType? ChartType = null, Energy Energy = Energy.Great) : IQuery<PumbilityProjection>;
}
