using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetDrawBySlugQuery(Guid Slug) : IQuery<DrawDto?>
    {
    }
}
