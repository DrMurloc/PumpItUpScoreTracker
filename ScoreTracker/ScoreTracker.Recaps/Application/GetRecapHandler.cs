using MassTransit;
using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Application;

internal sealed class GetRecapHandler(
        IUserReader users,
        IPlayerVisibilityReader visibility,
        ICommunityReader communities,
        IOfficialPlacementReader officialBoards,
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

        if (isYours && !isFinal && (!kept.IsUpToDate || dateTime.Now - kept.WorkedOutAt > ADay))
            await bus.Publish(new RecapSaga.WorkOutWhoWasOpenedCommand(player.Id), cancellationToken);

        var readable = await communities.GetPlayerMadeCommunitiesReadBy(viewer, cancellationToken);
        var mayRead = readable.Select(community => community.Id).ToHashSet();
        var deck = kept.Deck.ForSomebodyWhoMayRead(mayRead);
        var onTheBoards = readable.Where(community => !community.IsPrivate || community.Id == deck.Community?.CommunityId)
            .ToDictionary(community => community.Id, community => community.Name.ToString());
        var people = request.WithEverybody
            ? deck.EverybodyInIt().Concat(await everybodysSummaries.WhoCounts(request.Edition, cancellationToken))
            : deck.EverybodyInIt();
        var seen = await SeenBy(viewer, people.Where(id => id != player.Id).Distinct().ToArray(), cancellationToken);
        var summaries = await everybodysSummaries.Of(request.Edition, seen, cancellationToken);
        return new SeenRecap(player.Id, isYours, seen.Values.Append(you).ToDictionary(person => person.Id), deck)
        {
            IsPrivate = !player.IsPublic,
            IsSeenBySomebodySignedIn = viewer != null,
            WorkedOutOn = DateOnly.FromDateTime(kept.WorkedOutAt.UtcDateTime),
            IsFinal = isFinal,
            Shared = kept.Shared with { Communities = kept.Shared.Communities.Among(onTheBoards.Keys) },
            Summaries = summaries.Append(new KeyValuePair<Guid, RecapSummary>(player.Id, kept.Summary))
                .ToDictionary(person => person.Key, person => person.Value.ForSomebodyWhoMayRead(mayRead)),
            Communities = onTheBoards,
            NamesInFirst = request.WithTheNamesInFirst
                ? await NamesInFirstWith(player.Id, edition, kept, seen.Keys.ToHashSet(), cancellationToken)
                : Array.Empty<RecapPerson>()
        };
    }

    private async Task<IReadOnlyList<RecapPerson>> NamesInFirstWith(Guid player, RecapEdition edition, KeptRecap kept,
        IReadOnlySet<Guid> seen, CancellationToken cancellationToken)
    {
        if (kept.Deck.InTheWorld is not { OthersInFirst: > 0, Places: [var first, ..] } world) return Array.Empty<RecapPerson>();

        var namedAlready = world.InFirstToo.Where(seen.Contains).Append(player).ToHashSet();
        return (await officialBoards.GetNamesInFirstWith(MixEnum.Phoenix2, first.ChartId, edition.From,
                kept.WorkedOutAt < edition.Until ? kept.WorkedOutAt : edition.Until, RecapReader.NamesOnAWorldBoard, player, cancellationToken))
            .Where(name => name.AccountId is not { } account || !namedAlready.Contains(account))
            .Select(name => RecapPerson.OnABoard(name.Tag, name.Picture))
            .OrderBy(name => name.Name, StringComparer.OrdinalIgnoreCase).ToArray();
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
}
