using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetActiveDrawQuery(Guid? TournamentId) : IQuery<DrawDto?>
    {
    }
}
