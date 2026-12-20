using MediatR;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.EventCompetition.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetTournamentRoleInvitesQuery(Guid TournamentId)
        : IQuery<IEnumerable<TournamentRoleInviteRecord>>
    {
    }
}
