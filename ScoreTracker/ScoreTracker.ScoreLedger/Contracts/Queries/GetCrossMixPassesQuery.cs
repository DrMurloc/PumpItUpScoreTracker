using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCrossMixPassesQuery(MixEnum ExcludingMix, Guid? UserId = null)
    : IQuery<IReadOnlySet<Guid>>
{
}
