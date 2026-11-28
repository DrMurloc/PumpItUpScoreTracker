using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record RemoveTournamentRoleCommand(Guid TournamentId, Guid UserId) : IRequest
    {
    }
}
