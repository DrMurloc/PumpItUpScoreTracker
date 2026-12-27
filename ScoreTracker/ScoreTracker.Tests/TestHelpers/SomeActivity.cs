using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;

namespace ScoreTracker.Tests.TestHelpers;

internal sealed class SomeActivity
{
    public const string UnitedStates = Places.UnitedStates;

    private readonly List<PlayedSession> _sessions = new();
    private readonly List<SessionGainsRecord> _gains = new();
    private readonly List<CommunityOnRecord> _communities = new();
    private readonly List<User> _users = new();
    private readonly List<(Guid EventId, SessionWinsRecord Record, string[] OfferedTo)> _wins = new();
    private readonly List<PlayerStatsRecord> _stats = new();

    private User? _reader;

    public SomeActivity()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(() => _reader != null);
        CurrentUser.SetupGet(c => c.User).Returns(() => _reader!);
        Clock.SetupGet(c => c.Now).Returns(() => Now);
        Sessions.Setup(s => s.GetSessionsSince(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DateTimeOffset since, CancellationToken _) =>
                _sessions.Where(session => session.LastActivityAt >= since).ToArray());
        Communities.Setup(c => c.GetEverybody(It.IsAny<CancellationToken>())).ReturnsAsync(() => _communities.ToArray());
        Communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name name, CancellationToken _) => AsCommunity(name));
        Mediator.Setup(m => m.Send(It.IsAny<GetSessionGainsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _gains.ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityQuery>(), It.IsAny<CancellationToken>()))
            .Returns(async (GetCommunityQuery query, CancellationToken token) =>
                await Finder().Find(query.CommunityName, token) ?? throw new CommunityNotFoundException());
        Mediator.Setup(m => m.Send(It.IsAny<GetSessionWinsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetSessionWinsQuery query, CancellationToken _) => _wins
                .Where(win => (query.UserIds.Contains(win.Record.UserId) && win.Record.OccurredAt >= query.Since) ||
                              query.EventIds.Contains(win.EventId))
                .Select(win => win.Record).ToArray());
        Offered.Setup(o => o.GetEventsSharedWith(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid reader, IReadOnlyCollection<Guid> winners, MixEnum _, DateTimeOffset _, CancellationToken _) =>
                _wins.Where(win => winners.Contains(win.Record.UserId) && _communities.Any(community =>
                        win.OfferedTo.Contains(community.People.Name.ToString()) &&
                        community.People.Find(reader) != null && community.People.Find(win.Record.UserId) != null))
                    .Select(win => win.EventId).ToArray());
        Users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => _users.Where(user => ids.Contains(user.Id)).ToArray());
        Stats.Setup(s => s.GetEveryonesStats(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _stats.Select(stats => (stats, new HardmodeTotals(0, 0, 0, 0, 0, 0))).ToArray());
        Stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> ids, CancellationToken _) =>
                _stats.Where(stats => ids.Contains(stats.UserId)).ToArray());
    }

    public DateTimeOffset Now { get; set; } = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);

    public FeatureState Map { get; set; } = FeatureState.Live;

    public Mock<IPlayedSessionReader> Sessions { get; } = new();

    public Mock<ICommunityRepository> Communities { get; } = new();

    public Mock<ICommunityHighlightRepository> Offered { get; } = new();

    public Mock<ICurrentUserAccessor> CurrentUser { get; } = new();

    public Mock<IDateTimeOffsetAccessor> Clock { get; } = new();

    public Mock<IMediator> Mediator { get; } = new();

    public Mock<IPlayerStatsReader> Stats { get; } = new();

    public Mock<IUserReader> Users { get; } = new();

    public IMemoryCache Cache { get; init; } = new MemoryCache(new MemoryCacheOptions());

    public User Player(string name, string? country = null, bool isPublic = true, string? state = null)
    {
        var player = new UserBuilder().WithName(name).WithIsPublic(isPublic);
        if (country != null) player = player.WithCountry(country);
        if (state != null) player = player.FromState(state);
        _users.Add(player.Build());
        return _users[^1];
    }

    public SomeActivity ReadBy(User? reader)
    {
        _reader = reader;
        return this;
    }

    public CommunityOnRecord Community(string name, params User[] members)
    {
        return Add(name, CommunityPrivacyType.Public, false, members);
    }

    public CommunityOnRecord PrivateCommunity(string name, params User[] members)
    {
        return Add(name, CommunityPrivacyType.Private, false, members);
    }

    public CommunityOnRecord Place(string name, params User[] members)
    {
        return Add(name, CommunityPrivacyType.Public, true, members);
    }

    public Guid Played(User player, DateTimeOffset at, int passes = 0, int upscores = 0, int titles = 0,
        double pumbility = 0, double singles = 0, double doubles = 0, int folders = 0, int levels = 0, bool first = false)
    {
        var id = Guid.NewGuid();
        _sessions.Add(new PlayedSession(player.Id, new[] { id }, at, passes, upscores, first));
        if (titles + folders + levels > 0 || pumbility + singles + doubles > 0)
            _gains.Add(new SessionGainsRecord(player.Id, id, titles, folders, levels, pumbility, singles, doubles));
        return id;
    }

    public Guid Won(User player, Guid session, DateTimeOffset at, string[] offeredTo, params SignificantWin[] wins)
    {
        var eventId = Guid.NewGuid();
        _wins.Add((eventId, new SessionWinsRecord(player.Id, session, at, wins), offeredTo));
        return eventId;
    }

    public void Rated(User player, double all, double singles = 0, double doubles = 0)
    {
        _stats.Add(new PlayerStatsRecordBuilder().WithUserId(player.Id).WithPumbility(all, singles, doubles).Build());
    }

    public ActivityPicture Drawn()
    {
        return ActivityCounter.Draw(Now, _sessions, _gains, _communities);
    }

    public ActivityPictures Pictures()
    {
        var services = new ServiceCollection();
        services.AddTransient(_ => Sessions.Object);
        services.AddTransient(_ => Communities.Object);
        services.AddTransient(_ => Mediator.Object);
        services.AddTransient(_ => Clock.Object);
        return new ActivityPictures(Cache, services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>());
    }

    public CommunityFinder Finder()
    {
        return ACommunityMap.FinderOver(Communities, CurrentUser, Map);
    }

    private CommunityOnRecord Add(string name, CommunityPrivacyType privacy, bool isRegional, User[] members)
    {
        var community = new CommunityOnRecord(Guid.NewGuid(), privacy, new CommunityPeople(name, isRegional, members
            .Select(user => new CommunityPerson(user.Id, CommunityRole.Member, user.IsPublic, user.Country?.ToString(), user.State))
            .ToArray()));
        _communities.Add(community);
        return community;
    }

    private Community? AsCommunity(Name name)
    {
        var found = _communities.FirstOrDefault(community => community.People.Name == name);
        return found == null
            ? null
            : new Community(name, Guid.Empty, found.Privacy, found.People.Members.Select(member => member.UserId),
                Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), found.People.IsRegional);
    }
}
