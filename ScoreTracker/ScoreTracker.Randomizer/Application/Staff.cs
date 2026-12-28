using MediatR;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Randomizer.Application
{
    internal sealed class Staff(IMediator mediator, ICurrentUserAccessor currentUser)
    {
        public async Task EnsureCanOperateDraws(Guid? tournamentId, CancellationToken cancellationToken)
        {
            if (!currentUser.IsLoggedIn) throw new UserNotLoggedInException();
            if (tournamentId == null || currentUser.IsLoggedInAsAdmin) return;

            var roles = await mediator.Send(new GetTournamentRolesQuery(tournamentId.Value), cancellationToken);
            if (roles.All(r => r.UserId != currentUser.User.Id))
                throw new NotAuthorizedException("operate this tournament's draws");
        }

        public async Task EnsureOrganizer(Guid tournamentId, string action, CancellationToken cancellationToken)
        {
            if (!currentUser.IsLoggedIn) throw new UserNotLoggedInException();
            if (currentUser.IsLoggedInAsAdmin) return;

            var roles = await mediator.Send(new GetTournamentRolesQuery(tournamentId), cancellationToken);
            var allowed = roles.Any(r => r.UserId == currentUser.User.Id &&
                                         r.Role is TournamentRole.HeadTournamentOrganizer
                                             or TournamentRole.TournamentOrganizer);
            if (!allowed) throw new NotAuthorizedException(action);
        }
    }
}
