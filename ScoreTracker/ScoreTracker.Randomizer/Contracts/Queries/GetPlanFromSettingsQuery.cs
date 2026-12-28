using ScoreTracker.Domain.Models;

namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetPlanFromSettingsQuery(RandomSettings Settings) : IQuery<DrawPlan>;
}
