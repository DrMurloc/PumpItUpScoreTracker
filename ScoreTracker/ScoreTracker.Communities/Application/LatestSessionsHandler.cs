using MediatR;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Application;

internal sealed class LatestSessionsHandler(
    ActivityPictures pictures,
    ICommunityRepository communities,
    ICommunityHighlightRepository offered,
    CommunityFinder finder,
    ICurrentUserAccessor currentUser,
    IUserReader users,
    IMediator mediator)
    : IRequestHandler<GetLatestSessionsQuery, IReadOnlyList<LatestSessionRecord>>
{
    public async Task<IReadOnlyList<LatestSessionRecord>> Handle(GetLatestSessionsQuery request,
        CancellationToken cancellationToken)
    {
        var reader = currentUser.IsLoggedIn ? currentUser.User.Id : (Guid?)null;
        var pictureRead = pictures.Get(request.Mix, cancellationToken);
        var (people, seenIn) = request.CommunityName is { } name
            ? await InOne(name, pictureRead, reader, cancellationToken)
            : await OnTheMap(pictureRead, reader, cancellationToken);
        var picture = await pictureRead;

        var players = people.Values.Where(user => seenIn.Contains(user.Id)).ToArray();
        var wins = reader is { } id && people.GetValueOrDefault(id) is { } you
            ? await ReadableWins(request, picture, you, players, cancellationToken)
            : Enumerable.Empty<SessionWinsRecord>().ToLookup(win => win.SessionId);

        return players.SelectMany(user =>
            {
                var player = new SessionPlayerRecord(user.Id, user.Name, user.ProfileImage, user.IsPublic, user.Country,
                    user.State, seenIn[user.Id].OfType<Name>().ToArray());
                return picture.Sessions[user.Id].Where(session => session.Day >= picture.FirstDayShown)
                    .Select(session => Tell(request.Mix, player, session, wins, user.IsPublic || user.Id == reader));
            })
            .OfType<LatestSessionRecord>()
            .OrderByDescending(session => session.At)
            .ToArray();
    }

    private async Task<(IReadOnlyDictionary<Guid, User> People, ILookup<Guid, Name?> SeenIn)> OnTheMap(
        Task<ActivityPicture> pictureRead, Guid? reader, CancellationToken cancellationToken)
    {
        var everybodyRead = communities.GetEverybody(cancellationToken);
        var picture = await pictureRead;
        var seenIn = finder.ReadBy(reader, await everybodyRead)
            .SelectMany(community => community.People.Members
                .Where(member => picture.Sessions.Contains(member.UserId) && community.People.IsAtHome(member) &&
                                 community.People.IsSeenBy(reader, member))
                .Select(member => (member.UserId, community.People.Name)))
            .ToLookup(seen => seen.UserId, seen => (Name?)seen.Name);
        return (await Read(seenIn.Select(player => player.Key), reader, cancellationToken), seenIn);
    }

    private async Task<(IReadOnlyDictionary<Guid, User> People, ILookup<Guid, Name?> SeenIn)> InOne(Name name,
        Task<ActivityPicture> pictureRead, Guid? reader, CancellationToken cancellationToken)
    {
        var community = await mediator.Send(new GetCommunityQuery(name), cancellationToken);
        var picture = await pictureRead;
        var people = await Read(community.MemberIds.Where(picture.Sessions.Contains), reader, cancellationToken);
        var members = CommunityPeople.Of(community, people.Values);
        return (people, members.Members.Where(member => members.IsSeenBy(reader, member))
            .ToLookup(member => member.UserId, member => members.IsAtHome(member) ? community.Name : (Name?)null));
    }

    private async Task<IReadOnlyDictionary<Guid, User>> Read(IEnumerable<Guid> ids, Guid? reader,
        CancellationToken cancellationToken)
    {
        return (await users.GetUsers(ids.Concat(reader is { } id ? [id] : []).Distinct().ToArray(), cancellationToken))
            .ToDictionary(user => user.Id);
    }

    private async Task<ILookup<Guid, SessionWinsRecord>> ReadableWins(GetLatestSessionsQuery request,
        ActivityPicture picture, User you, IReadOnlyCollection<User> players, CancellationToken cancellationToken)
    {
        var firstDay = new DateTimeOffset(picture.FirstDayShown.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var open = players.Where(player => player.Id == you.Id || (player.IsPublic && you.IsPublic))
            .Select(player => player.Id).ToArray();
        var shared = await offered.GetEventsSharedWith(you.Id,
            players.Select(player => player.Id).Except(open).ToArray(), request.Mix, firstDay, cancellationToken);
        return (await mediator.Send(new GetSessionWinsQuery(request.Mix,
                request.CommunityName == null ? picture.AWeekAgo : firstDay, open, shared), cancellationToken))
            .ToLookup(win => win.SessionId);
    }

    private static LatestSessionRecord? Tell(MixEnum mix, SessionPlayerRecord player, CountedSession session,
        ILookup<Guid, SessionWinsRecord> readable, bool isOpen)
    {
        var wins = session.StoredSessionIds.SelectMany(id => readable[id]).OrderByDescending(win => win.OccurredAt)
            .SelectMany(win => win.Wins).Distinct().ToArray();
        if (isOpen)
            return new LatestSessionRecord(player, session.At, session.Day, session.IsFirst, session.Upscores,
                session.Sums, wins);
        return wins.Length == 0
            ? null
            : new LatestSessionRecord(player, session.At, session.Day, false, 0, WhatWinsSay.Of(mix, wins), wins);
    }
}
