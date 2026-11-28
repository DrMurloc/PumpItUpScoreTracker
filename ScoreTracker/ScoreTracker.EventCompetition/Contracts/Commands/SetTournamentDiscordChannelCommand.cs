using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record SetTournamentDiscordChannelCommand(Guid TournamentId, ulong? ChannelId) : IRequest
    {
    }
}
