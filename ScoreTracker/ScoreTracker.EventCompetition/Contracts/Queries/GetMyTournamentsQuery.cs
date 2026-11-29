using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetMyTournamentsQuery : IQuery<IEnumerable<TournamentRoleListing>>
    {
    }
}
