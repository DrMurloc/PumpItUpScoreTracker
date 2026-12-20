using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetTournamentDiscordChannelQuery(Guid TournamentId) : IQuery<ulong?>
    {
    }
}
