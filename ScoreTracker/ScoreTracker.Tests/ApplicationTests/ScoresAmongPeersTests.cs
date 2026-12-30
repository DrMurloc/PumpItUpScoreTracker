using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Rivals.Application;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ScoresAmongPeersTests
{
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly DateTimeOffset At = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Mock<ICommunityReader> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IRivalRepository> _rivals = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IPlayerStatsReader> _stats = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Dictionary<string, string> _settings = new();
    private readonly List<UserPhoenixScore> _bests = new();
    private readonly List<RivalEdge> _edges = new();
    private readonly List<Guid> _club = new();
    private readonly Chart _chart = new ChartBuilder().WithLevel(20).WithMix(MixEnum.Phoenix2).Build();
    private readonly PeerStandingReader _reader;

    public ScoresAmongPeersTests()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(Me).Build());
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _settings);
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, null, null, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { _chart });
        _rivals.Setup(r => r.GetRivalsOwnedBy(Me, It.IsAny<CancellationToken>())).ReturnsAsync(() => _edges.ToArray());
        _communities.Setup(c => c.GetUserCommunityMembers(Me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Dictionary<Name, IReadOnlyList<Guid>> { ["Night Owls"] = _club.Append(Me).ToArray() });
        _stats.Setup(s => s.GetStats(MixEnum.Phoenix2, Me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(Me, 1000, 21, 100, 0, 0, 800, 900000, 21, 800, 900000, 21, 700, 880000, 20, 20, 20, 20));
        PeersAre();
        _scores.Setup(s => s.GetPlayerScores(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IEnumerable<Guid> asked, IEnumerable<Guid> _, CancellationToken _) =>
                _bests.Where(best => !best.IsBroken && asked.Contains(best.UserId)).ToArray());
        _scores.Setup(s => s.GetBrokenBests(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(Guid, Guid)>());
        _scores.Setup(s => s.GetEveryonesScores(MixEnum.Phoenix2, _chart.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _bests.ToArray());
        _users.Setup(u => u.GetUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new UserBuilder().WithId(id).WithIsPublic(_bests.First(best => best.UserId == id).IsPublic).Build());
        _reader = new PeerStandingReader(_rivals.Object, new RivalSubjectResolver(_users.Object, _mediator.Object),
            new RivalScoreReader(_scores.Object, _mediator.Object), _communities.Object, _stats.Object, _scores.Object,
            charts.Object, _users.Object, Mock.Of<IPlayerVisibilityReader>(), _mediator.Object, _currentUser.Object,
            new MemoryCache(new MemoryCacheOptions()), NoBoard.Mock().Object);
    }

    private void PeersAre(params Guid[] peers)
    {
        _stats.Setup(s => s.GetPlayersByCompetitiveRange(MixEnum.Phoenix2, It.IsAny<ChartType?>(), It.IsAny<double>(), .5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(peers);
    }

    private Guid Somebody(int score, bool isPublic = true, bool isBroken = false)
    {
        var id = Guid.NewGuid();
        _bests.Add(new UserPhoenixScore(id, _chart.Id, isPublic ? $"P{score}" : "Anonymous", score, null, isBroken, isPublic));
        return id;
    }

    private Guid ARival(int score, bool isPublic = true)
    {
        var id = Somebody(score, isPublic);
        _edges.Add(new RivalEdge(Guid.NewGuid(), Me, id, null, At));
        return id;
    }

    private Guid AClubmate(int score, bool isPublic = true)
    {
        _club.Add(Somebody(score, isPublic));
        return _club[^1];
    }

    private void ILiveIn(string? country)
    {
        var me = new UserBuilder().WithId(Me);
        _currentUser.SetupGet(c => c.User).Returns((country == null ? me : me.WithCountry(country)).Build());
    }

    private void TheyAreIn(string community, bool isRegional, params Guid[] members)
    {
        var id = Guid.NewGuid();
        _settings[PeerSourceSelection.SettingKey] = new PeerSourceSelection(false, false, false, new HashSet<Guid> { id }).Serialize();
        _communities.Setup(c => c.GetUserCommunities(Me, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new CommunityOverviewRecord(community, CommunityPrivacyType.Public, 4, isRegional, id)]);
        _communities.Setup(c => c.GetMembers(community, It.IsAny<CancellationToken>())).ReturnsAsync(members.Append(Me).ToArray());
        _users.Setup(u => u.GetPublicUserIds(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> among, CancellationToken _) => among.Where(player => _bests.All(best => best.UserId != player || best.IsPublic)).ToArray());
    }

    private void MyBestIs(int score, bool isBroken = false)
    {
        _bests.Add(new UserPhoenixScore(Me, _chart.Id, "me", score, null, isBroken));
        _scores.Setup(s => s.GetBestScoresWithGhosts(MixEnum.Phoenix2, Me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(_chart.Id, score, null, isBroken, At) });
    }

    private Task<ScoresAmongPeers> Ask(params int[] scores)
    {
        return _reader.Handle(new GetScoresAmongPeersQuery(MixEnum.Phoenix2, _chart.Id,
            scores.Select(PhoenixScore.From).ToArray()), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "PEERS-011")]
    public async Task EveryScoreAskedForHasThePlaceItWouldTake()
    {
        MyBestIs(955_000);
        PeersAre(Me, Somebody(990_000), Somebody(970_000), Somebody(960_000), Somebody(950_000), Somebody(940_000));
        Somebody(999_000);

        var among = await Ask(955_000, 960_000, 975_000, 1_000_000);

        Assert.Equal([(4, 6), (3, 6), (2, 6), (1, 6)],
            among.Standings.Values.Select(standing => (standing.Place, standing.Cohort)));
        Assert.Equal(new MiddleScore(960_000, 5), among.HalfHave);
    }

    [Fact]
    public async Task ToAVisitorEveryPublicPlayerStandsInPlaceOfPeers()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        Somebody(990_000);
        Somebody(970_000);
        Somebody(960_000);
        Somebody(980_000, isPublic: false);
        Somebody(985_000, isBroken: true);

        var among = await Ask(965_000);
        await Ask(975_000);

        Assert.Equal((3, 4), (among.Standings[965_000].Place, among.Standings[965_000].Cohort));
        Assert.Equal(new MiddleScore(970_000, 3), among.HalfHave);
        Assert.Null(among.JustAhead);
        _scores.Verify(s => s.GetEveryonesScores(MixEnum.Phoenix2, _chart.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task JustAheadIsTheClosestRivalOrClubmateWithThePlaceOfPassingThem()
    {
        MyBestIs(955_000);
        PeersAre(Somebody(956_000), Somebody(960_500));
        AClubmate(955_000);
        ARival(970_000);
        var clubmate = AClubmate(960_000);
        ARival(940_000);

        var among = await Ask(955_000);

        Assert.Equal((clubmate, "P960000", 960_000, false, true), (among.JustAhead!.UserId, among.JustAhead.Name,
            (int)among.JustAhead.Score, among.JustAhead.IsRival, among.JustAhead.IsClubmate));
        Assert.NotNull(among.JustAhead.Avatar);
        Assert.Equal(2, among.Standings[among.JustAhead.ScoreToPass].Place);
    }

    [Fact]
    public async Task ARivalOnTheOfficialBoardsAloneCanBeJustAheadToo()
    {
        MyBestIs(955_000);
        ARival(970_000);
        _edges.Add(new RivalEdge(Guid.NewGuid(), Me, null, "PUMPKING#1", At));
        var avatar = new Uri("https://piu.test/king.png");
        _mediator.Setup(m => m.Send(It.Is<GetOfficialScoresForTagsQuery>(q => q.Tags.Single() == "PUMPKING#1"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialTagScores(At, new[] { new OfficialTagScore("PUMPKING#1", _chart.Id, 40, 960_000, avatar) }));

        Assert.Equal(new PlayerAhead(null, "PUMPKING#1", avatar, 960_000, true, false), (await Ask()).JustAhead);
        Assert.NotNull((await Ask()).JustAhead);

        _mediator.Verify(m => m.Send(It.IsAny<GetOfficialScoresForTagsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "VISIBLE-002")]
    public async Task APrivatePlayerIsNeverJustAhead()
    {
        MyBestIs(955_000);
        ARival(956_000, isPublic: false);
        AClubmate(957_000, isPublic: false);

        Assert.Null((await Ask()).JustAhead);

        var seen = ARival(970_000);
        Assert.Equal(seen, (await Ask()).JustAhead!.UserId);

        _users.Setup(u => u.GetUser(seen, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(seen).WithIsPublic(false).Build());
        Assert.Null((await Ask()).JustAhead);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "VISIBLE-002")]
    public async Task WhatHalfHaveIsNobodysExactScore(bool isLoggedIn)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(isLoggedIn);
        PeersAre(Somebody(990_412), Somebody(980_377), Somebody(971_163, isPublic: !isLoggedIn), Somebody(960_218), Somebody(950_944));

        Assert.Equal(new MiddleScore(971_000, 5), (await Ask()).HalfHave);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    public void EveryGradeBeginsOnAFullThousandSoWhatHalfHaveKeepsItsGrade(MixEnum mix)
    {
        Assert.All(PhoenixLetterGradeHelperMethods.LadderFor(mix),
            grade => Assert.Equal(0, grade.GetMinimumScoreFor(mix) % 1_000));
    }

    [Fact]
    public async Task NobodyIsAheadOfAPlayerWithoutAPassOrOnceOnlyPerfectGamesAre()
    {
        ARival(1_000_000);
        MyBestIs(955_000, isBroken: true);
        Assert.Null((await Ask()).JustAhead);

        ARival(970_000);
        Assert.Null((await Ask()).JustAhead);

        MyBestIs(980_000);
        Assert.Null((await Ask()).JustAhead);
    }

    [Fact]
    public async Task WithNoPeersTickedThereAreNoPlacesAndStillSomebodyAhead()
    {
        _settings[PeerSourceSelection.SettingKey] = PeerSourceSelection.Nothing.Serialize();
        MyBestIs(955_000);
        ARival(970_000);

        var among = await Ask(955_000);

        Assert.Empty(among.Standings);
        Assert.Null(among.HalfHave);
        Assert.NotNull(among.JustAhead);
    }

    [Fact]
    [Trait("Verifies", "PEERS-003")]
    public async Task OfACountrySomebodyIsAGuestOfOnlyThePublicPlayersCount()
    {
        TheyAreIn("Brazil", true, Somebody(990_000), Somebody(970_000, false), Somebody(960_000));

        ILiveIn("Brazil");
        var atHome = (await Ask(955_000)).Standings[955_000];
        ILiveIn("France");
        var asAGuest = (await Ask(955_000)).Standings[955_000];
        ILiveIn(null);
        var fromNowhere = (await Ask(955_000)).Standings[955_000];
        ILiveIn("Brazil");
        var backHome = (await Ask(955_000)).Standings[955_000];

        Assert.Equal([(4, 4), (3, 3), (3, 3), (4, 4)], new[] { atHome, asAGuest, fromNowhere, backHome }.Select(standing => (standing.Place, standing.Cohort)));
        _users.Verify(u => u.GetPublicUserIds(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "PEERS-003")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OfWorldOnlyThePublicPlayersCount(bool isRegional)
    {
        ILiveIn("Brazil");
        TheyAreIn("World", isRegional, Somebody(990_000), Somebody(970_000, false), Somebody(960_000));

        var standing = (await Ask(955_000)).Standings[955_000];

        Assert.Equal((3, 3), (standing.Place, standing.Cohort));
    }

    [Theory]
    [Trait("Verifies", "PEERS-003")]
    [InlineData("Brazil", true)]
    [InlineData("Night Owls", false)]
    public async Task OfOnesOwnCountryAndOfAClubEveryMemberCountsAndNobodyIsLookedUp(string community, bool isRegional)
    {
        ILiveIn("Brazil");
        TheyAreIn(community, isRegional, Somebody(990_000), Somebody(970_000, false), Somebody(960_000));

        var standing = (await Ask(955_000)).Standings[955_000];

        Assert.Equal((4, 4), (standing.Place, standing.Cohort));
        _users.Verify(u => u.GetPublicUserIds(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AMixScoredInLettersIsAskedNothing()
    {
        Assert.Equal(ScoresAmongPeers.None, await _reader.Handle(
            new GetScoresAmongPeersQuery(MixEnum.XX, _chart.Id, [900_000]), CancellationToken.None));
        _scores.VerifyNoOtherCalls();
        _rivals.VerifyNoOtherCalls();
    }
}
