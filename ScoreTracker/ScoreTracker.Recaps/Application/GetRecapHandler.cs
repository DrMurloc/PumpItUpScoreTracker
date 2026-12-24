using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class GetRecapHandler(
        IUserReader users,
        IPlayerVisibilityReader visibility,
        ICurrentUserAccessor currentUser,
        IRecapRepository recaps,
        IDateTimeOffsetAccessor dateTime)
    : IRequestHandler<GetRecapQuery, SeenRecap?>
{
    public async Task<SeenRecap?> Handle(GetRecapQuery request, CancellationToken cancellationToken)
    {
        var player = await users.GetUser(request.UserId, cancellationToken);
        Guid? viewer = currentUser.IsLoggedIn ? currentUser.User.Id : null;
        var isYours = viewer == request.UserId;
        if (player == null || (!player.IsPublic && !isYours)) return null;

        var you = RecapPerson.Of(player);
        if (await recaps.GetDeck(request.Edition, player.Id, cancellationToken) is not { } kept)
            return new SeenRecap(player.Id, isYours, new Dictionary<Guid, RecapPerson> { [player.Id] = you }, null);

        var seen = await SeenBy(viewer, kept.Deck.EverybodyInIt().Where(id => id != player.Id).Distinct().ToArray(),
            cancellationToken);
        return new SeenRecap(player.Id, isYours, seen.Append(you).ToDictionary(person => person.Id), kept.Deck)
        {
            WorkedOutOn = DateOnly.FromDateTime(kept.WorkedOutAt.UtcDateTime),
            IsFinal = RecapEditions.All.Any(e => e.Key == request.Edition && e.IsFinalAt(dateTime.Now))
        };
    }

    private async Task<IEnumerable<RecapPerson>> SeenBy(Guid? viewer, IReadOnlyCollection<Guid> people,
        CancellationToken cancellationToken)
    {
        if (people.Count == 0) return Array.Empty<RecapPerson>();

        var audience = await visibility.GetAudience(viewer, cancellationToken);
        return (await users.GetUsers(people, cancellationToken))
            .Where(user => audience.Describe(user.Id, user.IsPublic).CanView).Select(RecapPerson.Of);
    }
}
