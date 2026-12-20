using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetTournamentDrawsQuery(Guid TournamentId) : IQuery<IEnumerable<DrawDto>>
    {
    }
}
