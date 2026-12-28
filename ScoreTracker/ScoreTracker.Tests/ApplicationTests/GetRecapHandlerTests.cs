using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetRecapHandlerTests
{
    private static readonly DateTimeOffset InJanuary = new(2027, 1, 14, 23, 30, 0, TimeSpan.Zero);
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid Visitor = Guid.NewGuid();
    private static readonly Guid Crew = Guid.NewGuid();
    private static readonly RecapDeck Deck = new(Array.Empty<PlainFacts>())
    {
        Cover = new CoverSlide(new[] { MixEnum.Phoenix2, MixEnum.Phoenix }, false)
    };

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly Mock<IBus> _bus = new();
    private readonly Mock<IOfficialPlacementReader> _boards = new();
    private readonly Mock<ICommunityReader> _communities = new();
    private readonly List<ReadableCommunity> _readable = [new(Crew, "Example Crew", false)];
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IRecapRepository> _recaps = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IPlayerVisibilityReader> _visibility = new();
    private DateTimeOffset _now = InJanuary;

    private WhatToShowInstead NobodysScoresAreRead => new(null!, _recaps.Object, FakeDateTime.At(_now).Object);

    public GetRecapHandlerTests()
    {
        GivenTheDeck(Deck);
        GivenSummaries();
        _communities.Setup(c => c.GetPlayerMadeCommunitiesReadBy(It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _readable);
        _visibility.Setup(v => v.GetAudience(null, It.IsAny<CancellationToken>())).ReturnsAsync(PlayerAudience.Anonymous);
    }

    private void GivenTheDeck(RecapDeck deck, RecapShared? shared = null, bool isUpToDate = true, RecapSummary? summary = null)
    {
        _recaps.Setup(r => r.Get("2026", PlayerOne, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new KeptRecap(summary ?? new RecapSummary(false) { Type = PlayerType2026.Hipster }, deck,
                shared ?? new RecapShared(1_146), InJanuary, isUpToDate));
    }

    private void GivenSummaries(params (Guid Player, PlayerType2026 Type)[] summaries)
    {
        _recaps.Setup(r => r.GetSummaries("2026", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(summaries.ToDictionary(summary => summary.Player, summary => new RecapSummary(false) { Type = summary.Type }));
    }

    private static RecapDeck DeckOf(params (Guid Community, Guid[] Others)[] communities)
    {
        return Deck with
        {
            Communities = communities.Select(community => new CommunitySlide(community.Community,
                community.Others.Select(id => new Somebody(id, null)).ToArray(), community.Others.Length + 1)).ToArray(),
            KnownFrom = communities.ToDictionary(community => community.Community, community => (IReadOnlyList<Guid>)community.Others)
        };
    }

    private static RecapDeck DeckThatNames(IReadOnlyList<Guid> ofTheYear, IReadOnlyList<Guid> ofTheType)
    {
        return Deck with
        {
            Year = new YearSlide(new WhatHappened.TheRebuild(61, 0, Array.Empty<SoFar>()),
                new Dictionary<KindOfYear2026, int> { [KindOfYear2026.TheRebuild] = 103 }, ofTheYear),
            Type = new TypeSlide(PlayerType2026.PumpMashter,
                new[] { new Habit(new BadgeProof.PumpMashter(1.6, .7), .9) },
                new Dictionary<PlayerType2026, int> { [PlayerType2026.PumpMashter] = 57 }, ofTheType),
            KnownFrom = new Dictionary<Guid, IReadOnlyList<Guid>> { [Crew] = [.. ofTheYear, .. ofTheType] }
        };
    }

    private static User Somebody(Guid id, bool isPublic)
    {
        return new UserBuilder().WithId(id).WithName($"NAME {id}").WithIsPublic(isPublic).Build();
    }

    private void GivenPeople(params User[] people)
    {
        _users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => people.Where(p => ids.Contains(p.Id)).ToArray());
    }

    private void TheVisitorKnows(Guid? fromACommunity = null, Guid? asARival = null)
    {
        SignedInAs(Visitor);
        _visibility.Setup(v => v.GetAudience(Visitor, It.IsAny<CancellationToken>())).ReturnsAsync(new PlayerAudience(Visitor,
            new[] { fromACommunity }.OfType<Guid>().ToDictionary(id => id, _ => (IReadOnlyList<Name>)new[] { Name.From("Example Crew") }),
            new[] { asARival }.OfType<Guid>().ToHashSet()));
    }

    private void GivenPlayerOne(bool isPublic, string name = "PLAYERONE")
    {
        _users.Setup(u => u.GetUser(PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync(new UserBuilder()
            .WithId(PlayerOne).WithName(name).WithIsPublic(isPublic)
            .WithProfileImage(new Uri("https://example.com/one.png")).Build());
    }

    private void SignedInAs(Guid userId)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(userId).Build());
    }

    private Task<SeenRecap?> Open(string edition = "2026", bool withEverybody = false, bool withTheNamesInFirst = false)
    {
        return new GetRecapHandler(_users.Object, _visibility.Object, _communities.Object, _boards.Object, _currentUser.Object,
                _recaps.Object, new EverybodysSummaries(_recaps.Object, _cache), NobodysScoresAreRead, _bus.Object, FakeDateTime.At(_now).Object)
            .Handle(new GetRecapQuery(edition, PlayerOne) { WithEverybody = withEverybody, WithTheNamesInFirst = withTheNamesInFirst },
                CancellationToken.None);
    }

    [Theory]
    [Trait("Verifies", "DECK-008")]
    [Trait("Verifies", "DECK-029")]
    [InlineData(24, true, false)]
    [InlineData(25, true, true)]
    [InlineData(1, false, true)]
    [InlineData(24 * 40, false, false)]
    public async Task TheirOwnRecapOfTheDayBeforeOrOfBeforeAReleaseIsShownAsItIsAndAskedForAnewUnlessItsFinal(int hoursOld,
        bool isUpToDate, bool isAskedFor)
    {
        GivenPlayerOne(isPublic: true);
        SignedInAs(PlayerOne);
        GivenTheDeck(Deck, isUpToDate: isUpToDate);
        _now = InJanuary.AddHours(hoursOld);

        Assert.Same(Deck.Cover, (await Open())!.Deck!.Cover);

        _bus.Verify(b => b.Publish(new RecapSaga.WorkOutWhoWasOpenedCommand(PlayerOne), It.IsAny<CancellationToken>()),
            isAskedFor ? Times.Once() : Times.Never());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "DECK-029")]
    public async Task AnybodyElseSeesAnOldRecapAsItIsAndNothingIsWorkedOutForThem(bool isSignedIn)
    {
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(Deck, isUpToDate: false);
        if (isSignedIn) TheVisitorKnows();
        _now = InJanuary.AddDays(9);

        Assert.Same(Deck.Cover, (await Open())!.Deck!.Cover);

        _bus.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APublicPlayersRecapOpensForAVisitorWhoIsNotSignedIn()
    {
        GivenPlayerOne(isPublic: true);

        var recap = await Open();

        Assert.NotNull(recap);
        Assert.Same(Deck.Cover, recap.Deck!.Cover);
        Assert.Equal((false, false), (recap.IsYours, recap.IsPrivate));
        Assert.Equal(new RecapPerson(PlayerOne, "PLAYERONE", new Uri("https://example.com/one.png")),
            recap.People[recap.PlayerId]);
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersRecapOpensForThemselfSignedIn()
    {
        GivenPlayerOne(isPublic: false);
        SignedInAs(PlayerOne);

        var recap = await Open();

        Assert.NotNull(recap);
        Assert.True(recap.IsPrivate);
        Assert.True(recap.IsYours);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersRecapOpensForNobodyElse(bool isSignedIn)
    {
        GivenPlayerOne(isPublic: false);
        if (isSignedIn) SignedInAs(Guid.NewGuid());

        Assert.Null(await Open());
        _recaps.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task NoSuchAccountAnswersLikeAPrivateOne()
    {
        Assert.Null(await Open());
        _recaps.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("2027-01-14T23:30:00Z", false, false)]
    [InlineData("2027-01-14T23:30:00Z", true, false)]
    [InlineData("2027-02-06T23:30:00Z", false, true)]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "Y26OTHER-018")]
    public async Task WhoeverOpensSomebodyWithoutARecapLearnsTheirNameAndNothingOfTheirScores(string now, bool isSignedIn, bool isFinal)
    {
        GivenPlayerOne(isPublic: true);
        _recaps.Setup(r => r.Get("2026", PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync((KeptRecap?)null);
        if (isSignedIn) SignedInAs(Visitor);
        _now = DateTimeOffset.Parse(now);

        var recap = await Open();

        Assert.NotNull(recap);
        Assert.Null(recap.Deck);
        Assert.Equal(new InPlaceOfARecap.SatThisOneOut(), recap.InItsPlace);
        Assert.Equal((isFinal, isSignedIn), (recap.IsFinal, recap.IsSeenBySomebodySignedIn));
        Assert.Equal("PLAYERONE", Assert.Single(recap.People).Value.Name);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "Y26OTHER-017")]
    public async Task TheLastSlideKnowsWhetherWhoeverLooksIsSignedIn(bool isSignedIn)
    {
        GivenPlayerOne(isPublic: true);
        if (isSignedIn) TheVisitorKnows();

        var recap = await Open();

        Assert.Equal((false, isSignedIn, true), (recap!.IsYours, recap.IsSeenBySomebodySignedIn, recap.InItsPlace == null));
    }

    [Theory]
    [InlineData("PLAYERONE #1234", "PLAYERONE")]
    [InlineData("PLAYERONE#1234", "PLAYERONE")]
    [InlineData("TRACK #12", "TRACK #12")]
    [InlineData("#1234", "#1234")]
    [Trait("Verifies", "DECK-015")]
    public async Task ANameGoesWithoutTheNumberOfItsGameTag(string name, string shown)
    {
        GivenPlayerOne(isPublic: true, name);

        Assert.Equal(shown, (await Open())!.People[PlayerOne].Name);
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task AVisitorWhoIsNotSignedInReadsPublicNamesAlone()
    {
        var (inTheOpen, hidden) = (Guid.NewGuid(), Guid.NewGuid());
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckThatNames(new[] { hidden }, new[] { inTheOpen, hidden }));
        GivenPeople(Somebody(inTheOpen, true), Somebody(hidden, false));

        var recap = await Open();

        Assert.Equal(new[] { PlayerOne, inTheOpen }.ToHashSet(), recap!.People.Keys.ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task WhoSharesACommunityOrIsHeldAsARivalIsNamedToThatViewer()
    {
        var (mate, rival, neither) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckThatNames(new[] { mate, neither }, new[] { rival }));
        GivenPeople(Somebody(mate, false), Somebody(rival, false), Somebody(neither, false));
        TheVisitorKnows(mate, rival);

        var recap = await Open();

        Assert.Equal(new[] { PlayerOne, mate, rival }.ToHashSet(), recap!.People.Keys.ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "DECK-008")]
    public async Task SomebodyWhoTurnsPrivateIsGoneFromTheNextViewAFinalRecapToo()
    {
        var partner = Guid.NewGuid();
        GivenPlayerOne(isPublic: true);
        SignedInAs(PlayerOne);
        _visibility.Setup(v => v.GetAudience(PlayerOne, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlayerAudience.Anonymous with { ViewerId = PlayerOne });
        GivenTheDeck(DeckThatNames(new[] { partner }, Array.Empty<Guid>()));
        _now = RecapEditions.Year2026.FinalFrom.AddDays(90);

        GivenPeople(Somebody(partner, true));
        var before = await Open();
        GivenPeople(Somebody(partner, false));
        var after = await Open();

        Assert.Equal($"NAME {partner}", before!.People[partner].Name);
        Assert.False(after!.People.ContainsKey(partner));
        Assert.Equal([partner], after.Deck!.Year!.Known);
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    public async Task EverybodyOnThePageIsAskedForAtOnce()
    {
        var community = Enumerable.Range(0, 96).Select(_ => Guid.NewGuid()).ToArray();
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckThatNames(community.Append(PlayerOne).ToArray(), community));
        GivenPeople(community.Select(id => Somebody(id, true)).ToArray());
        TheVisitorKnows();

        var recap = await Open();

        Assert.Equal(97, recap!.People.Count);
        _users.Verify(u => u.GetUsers(It.Is<IEnumerable<Guid>>(ids => ids.Count() == 96), It.IsAny<CancellationToken>()),
            Times.Once);
        _users.Verify(u => u.GetUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        _users.VerifyNoOtherCalls();
        _visibility.Verify(v => v.GetAudience(Visitor, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    public async Task ARecapWithNobodyElseInItAsksForNobody()
    {
        GivenPlayerOne(isPublic: true);

        Assert.Equal(PlayerOne, Assert.Single((await Open())!.People).Key);

        _visibility.VerifyNoOtherCalls();
        _recaps.Verify(r => r.Get("2026", PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        _recaps.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "Y26FLAG-009")]
    public async Task OnlyThePeopleTheViewerMaySeeComeWithTheirSummaries()
    {
        var (seen, hidden) = (Guid.NewGuid(), Guid.NewGuid());
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckOf((Crew, [seen, hidden])));
        GivenPeople(Somebody(seen, true), Somebody(hidden, false));
        GivenSummaries((seen, PlayerType2026.Grinder), (hidden, PlayerType2026.Loyalist));

        var recap = await Open();

        Assert.Equal(new[] { (PlayerOne, PlayerType2026.Hipster), (seen, PlayerType2026.Grinder) }.ToHashSet(),
            recap!.Summaries.Select(summary => (summary.Key, summary.Value.Type!.Value)).ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "Y26-022")]
    public async Task EverybodysSummariesAreReadOnceForAllAndWhoMaySeeWhomEveryTime()
    {
        var one = Guid.NewGuid();
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckOf((Crew, [one])));
        GivenPeople(Somebody(one, true));
        GivenSummaries((one, PlayerType2026.Grinder));
        Assert.Contains(one, (await Open())!.Summaries.Keys);

        GivenPeople(Somebody(one, false));
        var recap = await Open();

        Assert.DoesNotContain(one, recap!.Summaries.Keys);
        Assert.DoesNotContain(one, recap.People.Keys);
        _recaps.Verify(r => r.GetSummaries("2026", null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "DECK-010")]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "DECK-030")]
    [Trait("Verifies", "Y26FLAG-005")]
    public async Task TheRestOfAListIsEverybodyWithARecapWhomTheViewerMaySeeWhetherThePlayerKnowsThemOrNot(bool isAskedFor)
    {
        var (known, stranger, mate, hidden, secondAccount) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var secret = Guid.NewGuid();
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckOf((Crew, [known])));
        GivenPeople(Somebody(known, true), Somebody(stranger, true), Somebody(mate, false), Somebody(hidden, false), Somebody(secondAccount, true));
        TheVisitorKnows(mate);
        _recaps.Setup(r => r.GetSummaries("2026", null, It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, RecapSummary>
        {
            [PlayerOne] = Having(), [known] = Having((Achievement2026.TacoCat, null)), [mate] = Having((Achievement2026.TacoCat, null)),
            [stranger] = Having((Achievement2026.TacoCat, null), (Achievement2026.TheLastStand, [secret])),
            [hidden] = Having((Achievement2026.TacoCat, null)), [secondAccount] = new(true)
        });

        var recap = (await Open(withEverybody: isAskedFor))!;

        Assert.Equal(isAskedFor ? [PlayerOne, known, stranger, mate] : new[] { PlayerOne, known }.ToHashSet(), recap.People.Keys.ToHashSet());
        Assert.Equal(recap.People.Keys.ToHashSet(), recap.Summaries.Keys.ToHashSet());
        if (isAskedFor) Assert.Equal([Achievement2026.TacoCat], recap.Summaries[stranger].Achievements.Keys);
        Assert.Equal([known], recap.Deck!.Known());
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "DECK-014")]
    public async Task TheRestOfAFirstPlaceComesFromTheOfficialBoardWithoutSayingWhoHasAnAccountHere()
    {
        var (chart, seen, hidden) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(Deck with
        {
            InTheWorld = new InTheWorld([new PlaceOnAChart(1, chart), new PlaceOnAChart(4, Guid.NewGuid())]) { OthersInFirst = 4, InFirstToo = [seen, hidden] }
        });
        GivenPeople(Somebody(seen, true), Somebody(hidden, false));
        var picture = new Uri("https://example.com/zeta.png");
        _boards.Setup(b => b.GetNamesInFirstWith(MixEnum.Phoenix2, chart, RecapEditions.Year2026.From, RecapEditions.Year2026.Until, 100, PlayerOne,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([new("ZETA#4321", picture, null), new("PLAYERONE#1111", null, PlayerOne), new("SEEN#2222", null, seen),
                new("beta#1234", null, hidden), new("ALPHA", null, null)]);

        var recap = (await Open(withTheNamesInFirst: true))!;

        Assert.Equal([RecapPerson.OnABoard("ALPHA", null), RecapPerson.OnABoard("beta", null), RecapPerson.OnABoard("ZETA", picture)], recap.NamesInFirst);
        Assert.All(recap.NamesInFirst, name => Assert.Equal(Guid.Empty, name.Id));
        Assert.Empty((await Open())!.NamesInFirst);
        _boards.Verify(b => b.GetNamesInFirstWith(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<int>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    public async Task ABoardWeekThatCameAfterTheRecapWasWorkedOutIsNotReadForItsFirstPlace()
    {
        GivenPlayerOne(isPublic: true);
        var workedOutAt = RecapEditions.Year2026.Until.AddDays(-9);
        _recaps.Setup(r => r.Get("2026", PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync(new KeptRecap(new RecapSummary(false),
            Deck with { InTheWorld = new InTheWorld([new PlaceOnAChart(1, Guid.NewGuid())]) { OthersInFirst = 4 } }, new RecapShared(1), workedOutAt, true));
        _boards.Setup(b => b.GetNamesInFirstWith(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<int>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await Open(withTheNamesInFirst: true);

        _boards.Verify(b => b.GetNamesInFirstWith(It.IsAny<MixEnum>(), It.IsAny<Guid>(), RecapEditions.Year2026.From, workedOutAt,
            It.IsAny<int>(), PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, null)]
    [InlineData(8, null)]
    [Trait("Verifies", "Y26-020")]
    public async Task WithoutAnybodyElseInFirstNoBoardIsRead(int place, int? others)
    {
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(Deck with { InTheWorld = new InTheWorld([new PlaceOnAChart(place, Guid.NewGuid())]) { OthersInFirst = others } });

        Assert.Empty((await Open(withTheNamesInFirst: true))!.NamesInFirst);
        GivenTheDeck(Deck);
        Assert.Empty((await Open(withTheNamesInFirst: true))!.NamesInFirst);
        _boards.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "Y26-020")]
    [Trait("Verifies", "Y26-022")]
    public async Task WhoeverTheDeckKnowsOrShowsInFirstPlaceIsReadAsTheViewerMaySeeThem()
    {
        var (known, first, partner, hidden) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckOf((Crew, [known, hidden])) with
        {
            InTheWorld = new InTheWorld([new PlaceOnAChart(1, Guid.NewGuid())]) { InFirstToo = [first, hidden] },
            More = new MoreSlide([new MoreDoor.DancePartner(partner, 5, 1)])
        });
        GivenPeople(Somebody(known, true), Somebody(first, true), Somebody(partner, true), Somebody(hidden, false));

        var recap = await Open();

        Assert.Equal(new[] { PlayerOne, known, first, partner }.ToHashSet(), recap!.People.Keys.ToHashSet());
    }

    private static GroupBoards<Guid> Ranked(params Guid[] communities)
    {
        return new GroupBoards<Guid>(communities.Length, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<Guid>>>
        {
            [GroupBoard2026.Songs] = communities.Select((community, i) => new Standing<Guid>(community, i + 1, 90 - i)).ToArray()
        });
    }

    private static RecapSummary Having(params (Achievement2026 Achievement, Guid[]? InCommunities)[] done)
    {
        return new RecapSummary(false)
        {
            Achievements = done.ToDictionary(one => one.Achievement, one => new Achieved(null, null, null, null) { InCommunities = one.InCommunities })
        };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "Y26FLAG-005")]
    [Trait("Verifies", "Y26FLAG-010")]
    [Trait("Verifies", "Y26FLAG-015")]
    public async Task APrivateCommunityIsInARecapForItsMembersAlone(bool isAMember)
    {
        var (secret, another, fromTheSecret, fromTheCrew, partner) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (elsewhere, theVisitorsOwn) = (Guid.NewGuid(), Guid.NewGuid());
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckOf((secret, [fromTheSecret, partner]), (Crew, [fromTheCrew])) with { More = new MoreSlide([new MoreDoor.DancePartner(partner, 31, 4)]) },
            new RecapShared(1_146) { Communities = Ranked(theVisitorsOwn, secret, elsewhere, Crew, another) },
            summary: Having((Achievement2026.TheLastStand, [secret]), (Achievement2026.FullHouse, [secret, Crew]), (Achievement2026.TacoCat, null)));
        GivenPeople(Somebody(fromTheSecret, true), Somebody(fromTheCrew, true), Somebody(partner, true));
        _recaps.Setup(r => r.GetSummaries("2026", null, It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, RecapSummary>
        {
            [fromTheCrew] = Having((Achievement2026.JustHoldOnToAllFighters, [elsewhere])),
            [partner] = Having((Achievement2026.JustHoldOnToAllFighters, [elsewhere, theVisitorsOwn]))
        });
        TheVisitorKnows();
        _readable.AddRange([new(another, "Step Club", false), new(theVisitorsOwn, "Night Shift", true)]);
        if (isAMember) _readable.Add(new(secret, "Secret Crew", true));

        var recap = (await Open())!;

        Assert.Equal(isAMember ? secret : Crew, recap.Deck!.Community!.CommunityId);
        Assert.Equal(isAMember ? [PlayerOne, fromTheSecret, fromTheCrew, partner] : new[] { PlayerOne, fromTheCrew, partner }.ToHashSet(), recap.People.Keys.ToHashSet());
        Assert.Equal(isAMember ? ["Secret Crew", "Example Crew", "Step Club"] : ["Example Crew", "Step Club"],
            recap.Shared.Communities.Boards[GroupBoard2026.Songs].Select(standing => recap.Communities[standing.Group]));
        Assert.Equal(isAMember ? (3, 2, 3) : (2, 1, 2), (recap.Shared.Communities.Groups,
            recap.Shared.Communities.PlaceOf(Crew, GroupBoard2026.Songs)!.Place, recap.Communities.Count));
        Assert.Equal(isAMember ? [Achievement2026.TheLastStand, Achievement2026.FullHouse, Achievement2026.TacoCat]
            : new[] { Achievement2026.FullHouse, Achievement2026.TacoCat }.ToHashSet(), recap.Summaries[PlayerOne].Achievements.Keys.ToHashSet());
        Assert.Equal((0, 1), (recap.Summaries[fromTheCrew].Achievements.Count, recap.Summaries[partner].Achievements.Count));
        _communities.Verify(c => c.GetPlayerMadeCommunitiesReadBy(Visitor, It.IsAny<CancellationToken>()), Times.Once);
        _communities.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "Y26FLAG-005")]
    public async Task WhatComesFromSeveralCommunitiesNamesItsChartOnlyToWhoMayReadThemAll(bool isAMember)
    {
        var (secret, chart) = (Guid.NewGuid(), Guid.NewGuid());
        GivenPlayerOne(isPublic: true);
        GivenTheDeck(DeckOf((Crew, [])), summary: new RecapSummary(false)
        {
            Achievements = new Dictionary<Achievement2026, Achieved>
            {
                [Achievement2026.TheLastStand] = new(chart, 4, null, null) { InCommunities = [secret, Crew] },
                [Achievement2026.TacoCat] = new(chart, null, null, 912_219)
            }
        });
        if (isAMember) _readable.Add(new(secret, "Secret Crew", true));

        var achievements = (await Open())!.Summaries[PlayerOne].Achievements;

        Assert.Equal((isAMember ? chart : (Guid?)null, (Guid?)chart),
            (achievements[Achievement2026.TheLastStand].ChartId, achievements[Achievement2026.TacoCat].ChartId));
    }

    [Theory]
    [InlineData("2027-01-14T23:30:00Z", false)]
    [InlineData("2027-02-01T11:59:00Z", false)]
    [InlineData("2027-02-01T12:00:00Z", true)]
    [Trait("Verifies", "DECK-020")]
    public async Task ItSaysWhichDayItWasWorkedOutAndWhetherItIsFinal(string now, bool isFinal)
    {
        GivenPlayerOne(isPublic: true);
        _now = DateTimeOffset.Parse(now);

        var recap = await Open();

        Assert.Equal((new DateOnly(2027, 1, 14), isFinal), (recap!.WorkedOutOn, recap.IsFinal));
    }
}
