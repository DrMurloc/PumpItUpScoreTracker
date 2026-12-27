using MassTransit;
using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class GetRecapHandler(
        IUserReader users,
        IPlayerVisibilityReader visibility,
        ICommunityReader communities,
        ICurrentUserAccessor currentUser,
        IRecapRepository recaps,
        EverybodysSummaries everybodysSummaries,
        WhatToShowInstead whatToShowInstead,
        IBus bus,
        IDateTimeOffsetAccessor dateTime)
    : IRequestHandler<GetRecapQuery, SeenRecap?>
{
    private static readonly TimeSpan ADay = TimeSpan.FromDays(1);

    public async Task<SeenRecap?> Handle(GetRecapQuery request, CancellationToken cancellationToken)
    {
        var player = await users.GetUser(request.UserId, cancellationToken);
        Guid? viewer = currentUser.IsLoggedIn ? currentUser.User.Id : null;
        var isYours = viewer == request.UserId;
        if (player == null || (!player.IsPublic && !isYours)) return null;

        var you = RecapPerson.Of(player);
        var edition = RecapEditions.All.First(e => e.Key == request.Edition);
        var isFinal = edition.IsFinalAt(dateTime.Now);
        if (await recaps.Get(request.Edition, player.Id, cancellationToken) is not { } kept)
            return new SeenRecap(player.Id, isYours, new Dictionary<Guid, RecapPerson> { [player.Id] = you }, null)
            {
                IsPrivate = !player.IsPublic, IsSeenBySomebodySignedIn = viewer != null, IsFinal = isFinal,
                InItsPlace = isYours
                    ? await whatToShowInstead.OfTheRecapOf(player.Id, edition, cancellationToken)
                    : new InPlaceOfARecap.SatThisOneOut()
            };

        if (!isFinal && (!kept.IsUpToDate || dateTime.Now - kept.WorkedOutAt > ADay))
            await bus.Publish(new RecapSaga.WorkOutWhoWasOpenedCommand(player.Id), cancellationToken);

        var seen = await SeenBy(viewer, kept.Deck.EverybodyInIt().Where(id => id != player.Id).Distinct().ToArray(),
            cancellationToken);
        var summaries = await everybodysSummaries.Of(request.Edition, seen, cancellationToken);
        return new SeenRecap(player.Id, isYours, seen.Values.Append(you).ToDictionary(person => person.Id), kept.Deck)
        {
            IsPrivate = !player.IsPublic,
            IsSeenBySomebodySignedIn = viewer != null,
            WorkedOutOn = DateOnly.FromDateTime(kept.WorkedOutAt.UtcDateTime),
            IsFinal = isFinal,
            Shared = kept.Shared,
            Summaries = summaries.Append(new KeyValuePair<Guid, RecapSummary>(player.Id, kept.Summary)).ToDictionary(),
            Communities = await CommunitiesNamedTo(viewer, kept, cancellationToken)
        };
    }

    private async Task<IReadOnlyDictionary<Guid, RecapPerson>> SeenBy(Guid? viewer, IReadOnlyCollection<Guid> people,
        CancellationToken cancellationToken)
    {
        if (people.Count == 0) return new Dictionary<Guid, RecapPerson>();

        var audience = await visibility.GetAudience(viewer, cancellationToken);
        return (await users.GetUsers(people, cancellationToken))
            .Where(user => audience.Describe(user.Id, user.IsPublic).CanView).Select(RecapPerson.Of)
            .ToDictionary(person => person.Id);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> CommunitiesNamedTo(Guid? viewer, KeptRecap kept,
        CancellationToken cancellationToken)
    {
        if (kept.Deck.Community is not { } community) return new Dictionary<Guid, string>();

        var onTheBoards = kept.Shared.Communities.Boards.Values.SelectMany(standings => standings)
            .Select(standing => standing.Group);
        return (await communities.GetNamesReadBy(viewer, onTheBoards.Append(community.CommunityId).Distinct().ToArray(),
            cancellationToken)).ToDictionary(name => name.Key, name => name.Value.ToString());
    }
}
