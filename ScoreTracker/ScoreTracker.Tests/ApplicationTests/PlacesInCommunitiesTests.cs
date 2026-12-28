using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Messages;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PlacesInCommunitiesTests
{
    private static readonly Guid Owner = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");
    private static readonly Guid PrivateFromSpain = Guid.NewGuid();
    private static readonly Guid PublicFromSpain = Guid.NewGuid();

    private readonly Mock<IBotClient> _bot = new();
    private readonly Mock<IBus> _bus = new();
    private readonly Mock<ICommunityRepository> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IDiscordFeedSubscriptionRepository> _feeds = new();
    private readonly Mock<ICommunityHighlightRepository> _highlights = new();
    private readonly Mock<ILocalizedTextAccessor> _localizer = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IUserReader> _users = new();

    public PlacesInCommunitiesTests()
    {
        _localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>())).Returns((string? _, string key) => key);
        _localizer.Setup(l => l.Get(It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<object[]>()))
            .Returns((string? _, string key, object[] _) => key);
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string>());
        _scores.Setup(s => s.GetPhoenixScores(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new UserPhoenixScore(PublicFromSpain, Guid.NewGuid(), "SEVILLA", 990_000, null, false) });
        _scores.Setup(s => s.GetJournaledChartCounts(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, int>());
    }

    private void SignIn(Guid id, string? country = null)
    {
        var user = new UserBuilder().WithId(id);
        if (country != null) user = user.WithCountry(country);
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(user.Build());
        _users.Setup(u => u.GetUser(id, It.IsAny<CancellationToken>())).ReturnsAsync(user.Build());
    }

    private Community Exists(string name, bool isRegional = true, params Guid[] members)
    {
        var community = new Community(name, isRegional ? Guid.Empty : Guid.NewGuid(), CommunityPrivacyType.Public,
            members, new[] { new Community.ChannelConfiguration(100) }, new Dictionary<Guid, DateOnly?>(), isRegional);
        _communities.Setup(c => c.GetCommunityByName(name, It.IsAny<CancellationToken>())).ReturnsAsync(community);
        _communities.Setup(c => c.GetCommunityId(name, It.IsAny<CancellationToken>())).ReturnsAsync(Guid.NewGuid());
        _communities.Setup(c => c.GetLeaderboard(It.IsAny<MixEnum>(), name, It.IsAny<CancellationToken>()))
            .ReturnsAsync(members.Select(id => new CommunityLeaderboardRecord(id.ToString(), id != PrivateFromSpain,
                new Uri("https://example.invalid/a.png"), id, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 0)).ToArray());
        _communities.Setup(c => c.GetRoster(name, It.IsAny<CancellationToken>()))
            .ReturnsAsync(members.Select(id => new CommunityMemberRecord(id, id.ToString(),
                new Uri("https://example.invalid/a.png"), CommunityRole.Member, CommunityPermission.None,
                id != PrivateFromSpain)).ToArray());
        return community;
    }

    private CommunityFinder Finder(FeatureState map)
    {
        return ACommunityMap.FinderOver(_communities, _currentUser, map);
    }

    private CommunitySaga Saga(FeatureState map)
    {
        return new CommunitySaga(_currentUser.Object, _communities.Object, _bot.Object, _users.Object,
            Mock.Of<IChartRepository>(), _scores.Object, _mediator.Object, Mock.Of<IPlayerStatsReader>(),
            Mock.Of<IDateTimeOffsetAccessor>(), _localizer.Object, _bus.Object, Finder(map));
    }

    private CommunityManagementSaga Management(FeatureState map)
    {
        return new CommunityManagementSaga(_communities.Object, _currentUser.Object, _mediator.Object, _bus.Object,
            Mock.Of<IDiscordRoleService>(), Mock.Of<IDiscordRoleRepository>(), Finder(map));
    }

    private DiscordRoleAdminSaga Discord(FeatureState map)
    {
        var roles = new Mock<IDiscordRoleRepository>();
        roles.Setup(r => r.GetMappings(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityTitleRoleRecord>());
        roles.Setup(r => r.GetGrants(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityDiscordGrantRecord>());
        return new DiscordRoleAdminSaga(roles.Object, _communities.Object, _bot.Object, _currentUser.Object,
            Mock.Of<IDiscordRoleService>(), Mock.Of<ITitleRepository>(), _users.Object, _bus.Object, Finder(map));
    }

    private BotCommandSaga Bot(FeatureState map)
    {
        return new BotCommandSaga(_bot.Object, _communities.Object, _feeds.Object, _mediator.Object,
            _currentUser.Object, _localizer.Object, Mock.Of<IDiscordRoleRepository>(), Mock.Of<IDiscordRoleService>(),
            Mock.Of<IDateTimeOffsetAccessor>(), _bus.Object, NullLogger<BotCommandSaga>.Instance, Finder(map),
            Mock.Of<IFeatureToggleReader>());
    }

    private static async Task<bool> Answers(Func<Task<bool>> ask)
    {
        try
        {
            return await ask();
        }
        catch (CommunityNotFoundException)
        {
            return false;
        }
    }

    private IReadOnlyDictionary<string, Func<Task<bool>>> EveryWayIn(string name, FeatureState map)
    {
        var ct = CancellationToken.None;
        var plays = new CommunityPlayerSaga(Finder(map), _currentUser.Object, _scores.Object, Mock.Of<IChartRepository>());

        async Task<bool> Done(Task command)
        {
            await command;
            return true;
        }

        return new Dictionary<string, Func<Task<bool>>>
        {
            ["the page"] = async () => await Saga(map).Handle(new GetCommunityQuery(name), ct) != null,
            ["the ranking"] = async () => (await Saga(map).Handle(new GetCommunityLeaderboardQuery(name, MixEnum.Phoenix2), ct)).Any(),
            ["the roster"] = async () => (await Management(map).Handle(new GetCommunityRosterQuery(name), ct)).Any(),
            ["my role"] = async () => (await Management(map).Handle(new GetMyCommunityRoleQuery(name), ct)).Role != null,
            ["the members"] = async () => (await Saga(map).Handle(new GetCommunityMembersQuery(name), ct)).Any(),
            ["a chart's scores"] = async () => (await Saga(map).Handle(new GetPhoenixRecordsForCommunityQuery(name, Guid.NewGuid(), MixEnum.Phoenix2), ct)).Any(),
            ["the charts played"] = async () => await plays.Handle(new GetCommunityPlayCountsQuery(name, MixEnum.Phoenix2), ct) != null,
            ["the co-op board"] = async () => await plays.Handle(new GetCommunityCoOpCompletionQuery(name, MixEnum.Phoenix2), ct) != null,
            ["its Discord page"] = async () => await Discord(map).Handle(new GetCommunityDiscordQuery(name), ct) != null,
            ["leaving"] = () => Done(Saga(map).Handle(new LeaveCommunityCommand(name), ct)),
            ["joining"] = () => Done(Saga(map).Handle(new JoinCommunityCommand(name, null), ct)),
            ["the bot's register"] = () => Done(Saga(map).Handle(new AddDiscordChannelToCommunityCommand(name, null, 7), ct)),
            ["the bot's unregister"] = () => Done(Saga(map).Handle(new RemoveDiscordChannelFromCommunityCommand(name, 100), ct))
        };
    }

    [Theory]
    [InlineData("Europe (Region)")]
    [InlineData("Oregon (Region)")]
    [InlineData("Asia")]
    public async Task UntilItIsLiveNoAddressOpensAPlaceForAnybodyButTheOwner(string name)
    {
        var member = Guid.NewGuid();
        Exists(name, true, member, Owner, PublicFromSpain);

        SignIn(member);
        foreach (var (way, ask) in EveryWayIn(name, FeatureState.SemiDark))
            Assert.False(await Answers(ask), $"A member got in by {way}.");
        SignIn(Owner);
        foreach (var (way, ask) in EveryWayIn(name, FeatureState.SemiDark))
            Assert.True(await Answers(ask), $"The owner didn't get in by {way}.");
        foreach (var (way, ask) in EveryWayIn(name, FeatureState.Dark))
            Assert.False(await Answers(ask), $"The owner got in by {way} while it's dark.");
        SignIn(member);
        foreach (var (way, ask) in EveryWayIn(name, FeatureState.Live))
            Assert.True(await Answers(ask), $"A member didn't get in by {way}, and it's Live.");
    }

    [Theory]
    [InlineData("Spain")]
    [InlineData("South Africa")]
    public async Task ACountryIsOpenAllAlong(string name)
    {
        var member = Guid.NewGuid();
        Exists(name, true, member, PublicFromSpain);
        SignIn(member);

        foreach (var (way, ask) in EveryWayIn(name, FeatureState.SemiDark))
            Assert.True(await Answers(ask), $"A member of {name} didn't get in by {way}.");
    }

    [Fact]
    public async Task ThePlayersEuropeOpensUnderItsOldNameUntilTheFlipAndAgainAfterTheWayBack()
    {
        var viewer = Guid.NewGuid();
        SignIn(viewer);
        Exists("Europe", false);
        Exists("Europe (Region)");
        var asToday = await Saga(FeatureState.SemiDark).Handle(new GetCommunityQuery("Europe"), CancellationToken.None);

        Exists("Europe");
        Exists("Europe (Community)", false);
        var flipped = await Saga(FeatureState.Live).Handle(new GetCommunityQuery("Europe"), CancellationToken.None);
        var setBack = await Saga(FeatureState.SemiDark).Handle(new GetCommunityQuery("Europe"), CancellationToken.None);

        Assert.Equal(("Europe", false), (asToday.Name.ToString(), asToday.IsRegional));
        Assert.Equal(("Europe", true), (flipped.Name.ToString(), flipped.IsRegional));
        Assert.Equal(("Europe (Community)", false), (setBack.Name.ToString(), setBack.IsRegional));
    }

    [Fact]
    public async Task DeletingThePlayersCommunityByItsOldNameAfterTheWayBackLeavesThePlaceAlone()
    {
        var creator = Guid.NewGuid();
        SignIn(creator);
        Exists("Europe");
        Exists("Europe (Community)", false);
        _communities.Setup(c => c.GetCommunityByName("Europe (Community)", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community("Europe (Community)", creator, CommunityPrivacyType.Public, false));

        await Management(FeatureState.SemiDark).Handle(new DeleteCommunityCommand("Europe"), CancellationToken.None);

        _communities.Verify(c => c.DeleteCommunity("Europe (Community)", It.IsAny<CancellationToken>()), Times.Once);
        _communities.Verify(c => c.DeleteCommunity("Europe", It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(FeatureState.SemiDark, false, new[] { "Europe", "Spain", "World" })]
    [InlineData(FeatureState.SemiDark, true, new[] { "Europe", "Spain", "World", "Europe (Region)", "Oregon (Region)" })]
    [InlineData(FeatureState.Live, false, new[] { "Europe", "Spain", "World", "Europe (Region)", "Oregon (Region)" })]
    [InlineData(FeatureState.Dark, true, new[] { "Europe", "Spain", "World" })]
    public async Task EveryListOfCommunitiesKnowsThePlacesOnlyWhenTheViewerMay(FeatureState map, bool isOwner,
        string[] expected)
    {
        var all = new[] { ("Europe", false), ("Spain", true), ("World", true), ("Europe (Region)", true), ("Oregon (Region)", true) }
            .Select(c => new CommunityOverviewRecord(c.Item1, CommunityPrivacyType.Public, 3, c.Item2, Guid.NewGuid()))
            .ToArray();
        _communities.Setup(c => c.GetCommunities(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(all);
        _communities.Setup(c => c.GetPublicCommunities(It.IsAny<CancellationToken>())).ReturnsAsync(all);
        SignIn(isOwner ? Owner : Guid.NewGuid());

        var mine = await Saga(map).Handle(new GetMyCommunitiesQuery(), CancellationToken.None);
        var listed = await Saga(map).Handle(new GetPublicCommunitiesQuery(), CancellationToken.None);

        Assert.Equal(expected, mine.Select(c => c.CommunityName.ToString()));
        Assert.Equal(expected, listed.Select(c => c.CommunityName.ToString()));
    }

    [Theory]
    [InlineData(FeatureState.SemiDark, new[] { "Spain" }, new[] { "Community — Spain" })]
    [InlineData(FeatureState.Live, new[] { "Europe (Region)", "Spain" }, new[] { "Community — Spain", "Community — Europe (Region)" })]
    public async Task TheBotOffersNoPlaceUntilItIsLive(FeatureState map, string[] names, string[] feeds)
    {
        _communities.Setup(c => c.GetPublicCommunities(It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            new CommunityOverviewRecord("Spain", CommunityPrivacyType.Public, 3, true, Guid.NewGuid()),
            new CommunityOverviewRecord("Europe (Region)", CommunityPrivacyType.Public, 3, true, Guid.NewGuid())
        });
        _communities.Setup(c => c.GetChannelCommunities(100, It.IsAny<CancellationToken>())).ReturnsAsync(new[]
            { new ChannelCommunityInfo("Spain", true), new ChannelCommunityInfo("Europe (Region)", true) });
        _feeds.Setup(f => f.GetForChannel(100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DiscordFeedSubscriptionRecord>());

        async Task<string[]> Offered(string option)
        {
            return (await Bot(map).Handle(new GetBotAutocompleteQuery(new BotAutocompleteRequest(new[] { "register" },
                option, "", new Dictionary<string, string>(), 300, 100, 200)), CancellationToken.None))
                .Select(choice => choice.Name).ToArray();
        }

        Assert.Equal(names, await Offered("name"));
        Assert.Equal(feeds, await Offered("feed"));
    }

    [Theory]
    [InlineData(FeatureState.SemiDark, "That community wasn't found.")]
    [InlineData(FeatureState.Live, "Your Discord is linked to {0} on PIU Scores, and {0} isn't in {1}. If you manage {1} from another account, link Discord to that account instead.")]
    public async Task LinkingAServerToAPlaceSaysNothingOfIt(FeatureState map, string answer)
    {
        Exists("Europe (Region)");
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().Build());

        var reply = await Bot(map).Handle(new HandleBotInteractionCommand(new BotInteraction(new[] { "link-server" },
            new Dictionary<string, string> { ["community"] = "Europe (Region)" }, 100, 200, 300, "Tester", true,
            InvokerCanManageGuild: true)), CancellationToken.None);

        Assert.Equal(answer, reply.Text);
    }

    [Theory]
    [InlineData(FeatureState.SemiDark, false)]
    [InlineData(FeatureState.Live, true)]
    public async Task ThePublicApiKnowsAPlaceOnlyOnceItIsLive(FeatureState map, bool known)
    {
        Exists("Europe (Region)", true, PublicFromSpain);
        SignIn(Owner);

        var members = await Saga(map).Handle(new GetCommunityMembersForViewerQuery("Europe (Region)", Owner),
            CancellationToken.None);

        Assert.Equal(known, members != null);
    }

    [Theory]
    [InlineData(FeatureState.SemiDark, false, false)]
    [InlineData(FeatureState.SemiDark, true, true)]
    [InlineData(FeatureState.Live, false, true)]
    public async Task TheWinsWidgetReadsAPlaceOnlyWhenTheViewerMay(FeatureState map, bool isOwner, bool reads)
    {
        SignIn(isOwner ? Owner : Guid.NewGuid());
        _highlights.Setup(h => h.GetVisibleEventIds(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<Name>>(),
                It.IsAny<bool>(), It.IsAny<MixEnum>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());

        await new GetMyCommunityHighlightsHandler(_highlights.Object, _currentUser.Object, _mediator.Object, Finder(map))
            .Handle(new GetMyCommunityHighlightsQuery(new Name[] { "Europe (Region)" }, MixEnum.Phoenix2, true, 30),
                CancellationToken.None);

        _highlights.Verify(h => h.GetVisibleEventIds(It.IsAny<Guid>(), It.IsAny<IReadOnlyCollection<Name>>(), reads,
            MixEnum.Phoenix2, 30, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("Spain")]
    [InlineData("Europe")]
    [InlineData("Oregon")]
    [Trait("Verifies", "CMTY-006")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task TheMembersOfAPlaceSeeItsPrivatePlayersAndEverybodyElseSeesThePublicOnes(string place)
    {
        var guest = Guid.NewGuid();
        Exists(place, true, PrivateFromSpain, PublicFromSpain, guest);

        async Task<(Guid[] Ranked, Guid[] Listed)> Seen()
        {
            var ranking = await Saga(FeatureState.Live).Handle(new GetCommunityLeaderboardQuery(place, MixEnum.Phoenix2),
                CancellationToken.None);
            var roster = await Management(FeatureState.Live).Handle(new GetCommunityRosterQuery(place),
                CancellationToken.None);
            return (ranking.Select(r => r.UserId).ToArray(), roster.Select(m => m.UserId).ToArray());
        }

        var visitor = await Seen();
        SignIn(Guid.NewGuid());
        var outsider = await Seen();
        SignIn(guest);
        var member = await Seen();

        foreach (var seen in new[] { visitor.Ranked, visitor.Listed, outsider.Ranked, outsider.Listed })
            Assert.Equal(new[] { PublicFromSpain, guest }, seen);
        foreach (var seen in new[] { member.Ranked, member.Listed })
            Assert.Equal(new[] { PrivateFromSpain, PublicFromSpain, guest }, seen);
    }

    [Theory]
    [InlineData(null, "Spain")]
    [InlineData("Peru", "Spain")]
    [InlineData("Peru", "Europe")]
    [InlineData("Peru", "Oregon")]
    [Trait("Verifies", "PLACE-005")]
    [Trait("Verifies", "CMTY-008")]
    public async Task AnybodyJoinsAPlaceTheyDoNotLiveInAndLeavesItAgain(string? country, string place)
    {
        var player = Guid.NewGuid();
        SignIn(player, country);
        Exists(place);

        await Saga(FeatureState.Live).Handle(new JoinCommunityCommand(place, null), CancellationToken.None);
        Exists(place, true, player);
        await Saga(FeatureState.Live).Handle(new LeaveCommunityCommand(place), CancellationToken.None);

        _communities.Verify(c => c.AddMembership(place, player, It.IsAny<CancellationToken>()), Times.Once);
        _communities.Verify(c => c.RemoveMembership(place, player, It.IsAny<CancellationToken>()), Times.Once);
        _bot.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("World")]
    [InlineData("Spain")]
    [InlineData("Europe")]
    [Trait("Verifies", "PLACE-005")]
    [Trait("Verifies", "CMTY-008")]
    [Trait("Verifies", "CMTY-014")]
    public async Task NobodyJoinsOrLeavesWorldOrAPlaceTheyLiveInByHand(string name)
    {
        var player = Guid.NewGuid();
        SignIn(player, "Spain");
        Exists(name);

        await Assert.ThrowsAsync<DeniedFromCommunityException>(() =>
            Saga(FeatureState.Live).Handle(new JoinCommunityCommand(name, null), CancellationToken.None));
        Exists(name, true, player);
        await Assert.ThrowsAsync<DeniedFromCommunityException>(() =>
            Saga(FeatureState.Live).Handle(new LeaveCommunityCommand(name), CancellationToken.None));

        _communities.Verify(c => c.AddMembership(It.IsAny<Name>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _communities.Verify(c => c.RemoveMembership(It.IsAny<Name>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UntilItIsLiveNobodyIsRefusedACountryTheyCouldJoinOrLeaveBefore()
    {
        var player = Guid.NewGuid();
        SignIn(player, "Spain");
        Exists("Spain");

        await Saga(FeatureState.SemiDark).Handle(new JoinCommunityCommand("Spain", null), CancellationToken.None);
        Exists("Spain", true, player);
        await Saga(FeatureState.SemiDark).Handle(new LeaveCommunityCommand("Spain"), CancellationToken.None);

        _communities.Verify(c => c.AddMembership("Spain", player, It.IsAny<CancellationToken>()), Times.Once);
        _communities.Verify(c => c.RemoveMembership("Spain", player, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLACE-003")]
    public async Task TheSitePutsAPlayerIntoAPlaceNobodyIsShownYetAndAnnouncesItNoMoreThanACountry()
    {
        var player = Guid.NewGuid();
        Exists("Europe (Region)");

        await Saga(FeatureState.SemiDark).Handle(new JoinCommunityCommand("Europe (Region)", null, player),
            CancellationToken.None);

        _communities.Verify(c => c.AddMembership("Europe (Region)", player, It.IsAny<CancellationToken>()), Times.Once);
        _bus.Verify(b => b.Publish(It.IsAny<ReconcileDiscordRolesCommand>(), It.IsAny<CancellationToken>()), Times.Once);
        _bus.VerifyNoOtherCalls();
        _bot.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("ohio", FeatureState.Live, true)]
    [InlineData("Europe", FeatureState.Live, true)]
    [InlineData("Iceland", FeatureState.Live, true)]
    [InlineData("Ohio Steppers", FeatureState.Live, false)]
    [InlineData("ohio", FeatureState.SemiDark, false)]
    [Trait("Verifies", "PLACE-008")]
    [Trait("Verifies", "CMTY-005")]
    public async Task OnceItIsLiveAPlacesNameIsTakenWhetherOrNotAnybodyIsThere(string name, FeatureState map, bool taken)
    {
        SignIn(Guid.NewGuid());
        _communities.Setup(c => c.IsNamedLikeAPlace(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name asked, CancellationToken _) => Places.Named(asked) != null);

        var says = await Saga(map).Handle(new DoesCommunityExistQuery(name), CancellationToken.None);
        var create = () => Saga(map).Handle(new CreateCommunityCommand(name, CommunityPrivacyType.Public),
            CancellationToken.None);

        Assert.Equal(taken, says);
        if (taken) await Assert.ThrowsAsync<CommunityAlreadyExistsException>(create);
        else await create();
        _communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            taken ? Times.Never : Times.Once);
    }

    [Fact]
    public async Task ANameAHiddenPlaceHoldsIsNeverWrittenOver()
    {
        SignIn(Guid.NewGuid());
        Exists("Europe (Region)");

        await Assert.ThrowsAsync<CommunityAlreadyExistsException>(() => Saga(FeatureState.SemiDark)
            .Handle(new CreateCommunityCommand("Europe (Region)", CommunityPrivacyType.Private), CancellationToken.None));

        _communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
