using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record RedeemTournamentRoleInviteCommand(Guid Token) : IRequest<Guid>
    {
    }
}
