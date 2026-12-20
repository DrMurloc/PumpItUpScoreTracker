using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record DeleteTournamentRoleInviteCommand(Guid TournamentId, Guid Token) : IRequest
    {
    }
}
