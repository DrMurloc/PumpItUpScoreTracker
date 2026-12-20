using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetPumbilityTitleCohortQuery(Guid UserId, MixEnum Mix = MixEnum.Phoenix,
        PumbilityPool Pool = PumbilityPool.Total, Name? Band = null) : IQuery<PumbilityCohortRecord>;
}
