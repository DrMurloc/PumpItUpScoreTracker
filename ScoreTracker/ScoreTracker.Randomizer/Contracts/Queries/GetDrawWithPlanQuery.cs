using ScoreTracker.Domain.Models;

namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetDrawWithPlanQuery(DrawDto Draw, RandomSettings? Remembered) : IQuery<DrawDto>;
}
