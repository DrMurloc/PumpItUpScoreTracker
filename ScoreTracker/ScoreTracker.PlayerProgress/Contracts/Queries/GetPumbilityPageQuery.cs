using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetPumbilityPageQuery(Guid UserId, MixEnum Mix = MixEnum.Phoenix,
        ChartType? Pool = null, Energy Energy = Energy.Great) : IQuery<PumbilityPageRecord>;
}
