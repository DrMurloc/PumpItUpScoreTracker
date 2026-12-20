using MediatR;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record CreateTournamentRoleInviteCommand(Guid TournamentId, TournamentRole Role,
        DateTimeOffset? ExpiresAt) : IRequest<Guid>
    {
    }
}
