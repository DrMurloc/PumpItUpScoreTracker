using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record ProjectPhoenix2CarryoverQuery(Guid UserId, ChartType? Pool = null)
        : IQuery<Phoenix2CarryoverRecord>;
}
