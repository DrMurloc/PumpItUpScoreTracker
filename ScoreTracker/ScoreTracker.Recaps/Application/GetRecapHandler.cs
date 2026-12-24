using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class GetRecapHandler(
        IUserReader users,
        ICurrentUserAccessor currentUser,
        IRecapRepository recaps)
    : IRequestHandler<GetRecapQuery, SeenRecap?>
{
    public async Task<SeenRecap?> Handle(GetRecapQuery request, CancellationToken cancellationToken)
    {
        var player = await users.GetUser(request.UserId, cancellationToken);
        var isYours = currentUser.IsLoggedIn && currentUser.User.Id == request.UserId;
        if (player == null || (!player.IsPublic && !isYours)) return null;

        return new SeenRecap(player.Id, isYours,
            new Dictionary<Guid, RecapPerson> { [player.Id] = RecapPerson.Of(player) },
            await recaps.GetDeck(request.Edition, player.Id, cancellationToken));
    }
}
