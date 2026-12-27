using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Communities.Infrastructure;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class PlacesRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);
    private static readonly CancellationToken None = CancellationToken.None;

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public PlacesRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFCommunitiesRepository Communities() =>
        new(_fixture.DbContextFactory, Mock.Of<IPlayerStatsReader>(), Mock.Of<IScoreReader>(),
            new MemoryCache(new MemoryCacheOptions()), Mock.Of<IDateTimeOffsetAccessor>(d => d.Now == Now));

    private Task Keeps(string name, params Guid[] members) =>
        Communities().SaveCommunity(new Community(name, Guid.Empty, CommunityPrivacyType.Public, members,
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), true), None);

    private Task Made(string name, params Guid[] members) =>
        Communities().SaveCommunity(new Community(name, members[0], CommunityPrivacyType.Public, members,
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false), None);

    private async Task Run(string sql)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlRawAsync(sql);
    }

    private async Task<string[]> BigRegionsOf(Guid player) =>
        (await Communities().GetCommunities(player, None)).Where(c => c.IsBigRegionOrState)
        .Select(c => c.CommunityName.ToString()).ToArray();

    private CommunityFinder Finder(FeatureState map, ICurrentUserAccessor viewer)
    {
        var toggles = new Mock<IFeatureToggleReader>();
        toggles.Setup(t => t.IsOnFor(FeatureToggle.CommunityMap, It.IsAny<User?>()))
            .Returns((FeatureToggle _, User? person) => map.IsOnFor(person));
        return new CommunityFinder(Communities(), viewer, toggles.Object);
    }

    private CommunitySaga Saga(FeatureState map, Guid? viewer = null)
    {
        var users = new EFUserRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        var user = viewer is { } id ? ((IUserReader)users).GetUser(id).Result : null;
        var currentUser = Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn == (user != null) && c.User == user);
        return new CommunitySaga(currentUser, Communities(), Mock.Of<IBotClient>(), users, Mock.Of<IChartRepository>(),
            Mock.Of<IScoreReader>(), Mock.Of<IMediator>(), Mock.Of<IPlayerStatsReader>(),
            Mock.Of<IDateTimeOffsetAccessor>(d => d.Now == Now), Mock.Of<ILocalizedTextAccessor>(), Mock.Of<IBus>(),
            Finder(map, currentUser));
    }

    private Task Press(FeatureState map) => Consume(map, new FeatureStateSetEvent(FeatureToggle.CommunityMap));

    private Task Consume<T>(FeatureState map, T message) where T : class
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<JoinCommunityCommand>(), It.IsAny<CancellationToken>()))
            .Returns((JoinCommunityCommand join, CancellationToken token) => Saga(map).Handle(join, token));
        mediator.Setup(m => m.Send(It.IsAny<LeaveCommunityCommand>(), It.IsAny<CancellationToken>()))
            .Returns((LeaveCommunityCommand leave, CancellationToken token) => Saga(map).Handle(leave, token));
        var places = new PlacesSaga(Communities(), Finder(map, Mock.Of<ICurrentUserAccessor>()), mediator.Object);
        return ((IConsumer<T>)(object)places).Consume(Mock.Of<ConsumeContext<T>>(c => c.Message == message));
    }

    private async Task<Guid> PlayerFrom(string? country)
    {
        var id = await _seed.SeedUserAsync(isPublic: false);
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.User.Where(u => u.Id == id).ExecuteUpdateAsync(u => u.SetProperty(p => p.CountryName, country));
        return id;
    }

    private async Task<string[]> Everything()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var communities = await database.Set<CommunityEntity>().ToDictionaryAsync(c => c.Id);
        var members = await database.Set<CommunityMembershipEntity>().ToArrayAsync();
        var highlights = await database.Set<CommunityHighlightEntity>().CountAsync();
        var channels = await database.Set<CommunityChannelEntity>().CountAsync();
        return communities.Values.Select(c => $"{c.Id} {c.Name} {c.OwningUserId} {c.PrivacyType} {c.IsRegional}")
            .Concat(members.Select(m => $"{m.Id} {communities[m.CommunityId].Name} {m.UserId} {m.Role} {m.JoinedAt}"))
            .Append($"{highlights} highlights").Append($"{channels} channels").Order(StringComparer.Ordinal).ToArray();
    }

    private async Task<Guid> Widget(string configJson, string type = "community-highlights")
    {
        var id = Guid.NewGuid();
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlAsync($"""
            INSERT INTO [scores].[HomePageWidget] ([Id], [PageId], [WidgetType], [Ordinal], [SizePreset], [ConfigJson], [ConfigVersion])
            VALUES ({id}, {Guid.NewGuid()}, {type}, 0, '2x1', {configJson}, 1)
            """);
        return id;
    }

    private async Task<string> ConfigOf(Guid widget)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Database
            .SqlQuery<string>($"SELECT [ConfigJson] AS [Value] FROM [scores].[HomePageWidget] WHERE [Id] = {widget}")
            .ToArrayAsync()).Single();
    }

    [Fact]
    [Trait("Verifies", "PLACE-003")]
    [Trait("Verifies", "CMTY-014")]
    public async Task TheFirstPressPutsEverybodyFromACountryIntoTheBigRegionTheListSays()
    {
        var playersOf = new Dictionary<string, Guid>();
        foreach (var country in Places.All.Where(place => place.IsCountry))
        {
            playersOf[country.Name] = await PlayerFrom(country.Name);
            await Keeps(country.Name, playersOf[country.Name]);
        }

        var nowhere = await PlayerFrom(null);
        var leftThemAll = await PlayerFrom("Spain");
        await Made("Europe", nowhere, playersOf["Peru"]);

        await Communities().FillBigRegions(None);

        foreach (var country in Places.All.Where(place => place.IsCountry))
            Assert.Equal(country.BigRegion == null ? [] : [$"{country.BigRegion} (Region)"],
                await BigRegionsOf(playersOf[country.Name]));
        Assert.Equal("Europe", Assert.Single(await Communities().GetCommunities(nowhere, None)).CommunityName.ToString());
        Assert.Empty(await Communities().GetCommunities(leftThemAll, None));
        var region = await Communities().GetCommunityByName("Europe (Region)", None);
        Assert.Equal((Guid.Empty, CommunityPrivacyType.Public, true, 24),
            (region!.OwnerId, region.PrivacyType, region.IsRegional, region.MemberIds.Count));
        Assert.All(region.Members, member => Assert.Equal((CommunityRole.Member, Now), (member.Role, member.JoinedAt)));
        Assert.Equal(2, (await Communities().GetCommunityByName("Europe", None))!.MemberIds.Count);
    }

    [Fact]
    public async Task ARegionAPlayerMadeByMovingInFirstIsFilledAndNotMadeAgain()
    {
        var (peru, chile, guest) = (await PlayerFrom("Peru"), await PlayerFrom("Chile"), await PlayerFrom("Spain"));
        await Keeps("Peru", peru);
        await Keeps("Chile", chile);
        await Keeps("Latin America (Region)", peru, guest);
        var id = await Communities().GetCommunityId("Latin America (Region)", None);

        await Communities().FillBigRegions(None);

        Assert.Equal(id, await Communities().GetCommunityId("Latin America (Region)", None));
        Assert.Equal(new[] { peru, chile, guest }.Order(),
            (await Communities().GetCommunityByName("Latin America (Region)", None))!.MemberIds.Order());
        Assert.Single(await Names(), name => name.StartsWith("Latin America"));
    }

    [Fact]
    public async Task EveryPressAfterTheFirstChangesNothingUntilSomebodyIsMissing()
    {
        await Keeps("Spain", await PlayerFrom("Spain"));
        await Made("Europe", await PlayerFrom("Canada"));
        await Press(FeatureState.Dark);
        var dark = await Everything();

        await Press(FeatureState.SemiDark);
        await Press(FeatureState.SemiDark);
        Assert.Equal(dark, await Everything());

        await Press(FeatureState.Live);
        var live = await Everything();
        Assert.Contains("Europe (Community)", await Names());
        await Press(FeatureState.Live);
        await Press(FeatureState.SemiDark);
        await Press(FeatureState.Live);
        Assert.Equal(live, await Everything());

        var italy = await PlayerFrom("Italy");
        await Keeps("Italy", italy);
        await Press(FeatureState.SemiDark);
        Assert.Equal(new[] { "Europe" }, await BigRegionsOf(italy));
        Assert.Equal(new[]
        {
            "Asia", "Europe", "Europe (Community)", "Italy", "Latin America", "Middle East and Africa", "Oceania", "Spain"
        }, await Names());
    }

    [Fact]
    public async Task LiveMakesAndFillsThemByItselfWhenNoOtherPressCameFirst()
    {
        var spain = await PlayerFrom("Spain");
        await Keeps("Spain", spain);
        await Made("Europe", await PlayerFrom("Canada"));

        await Press(FeatureState.Live);

        Assert.Equal(new[] { "Europe" }, await BigRegionsOf(spain));
        Assert.Contains("Europe (Community)", await Names());
    }

    [Fact]
    public async Task WhoeverIsBannedStaysBannedAndNobodyIsPutInTwice()
    {
        var (outOfEurope, outOfSpain) = (await PlayerFrom("Spain"), await PlayerFrom("Spain"));
        await Keeps("Europe (Region)", outOfEurope);
        await Keeps("Spain", outOfEurope, outOfSpain);
        var europe = await Communities().GetCommunityId("Europe (Region)", None);
        await Run($"UPDATE [scores].[CommunityMembership] SET [Role] = 'Banned' WHERE [UserId] = '{outOfSpain}' OR [CommunityId] = '{europe}'");

        await Communities().FillBigRegions(None);
        await Communities().FillBigRegions(None);

        var region = await Communities().GetCommunityByName("Europe (Region)", None);
        Assert.Equal(new[] { outOfEurope }, region!.BannedUserIds);
        Assert.Empty(region.MemberIds);
    }

    [Fact]
    public async Task ACommunityPlayersMadeUnderTheNewNameIsNeverFilled()
    {
        var (spain, creator) = (await PlayerFrom("Spain"), await PlayerFrom("Peru"));
        await Keeps("Spain", spain);
        await Keeps("Peru", creator);
        await Made("Europe (Region)", creator);

        await Communities().FillBigRegions(None);

        Assert.Equal(new[] { creator }, (await Communities().GetCommunityByName("Europe (Region)", None))!.MemberIds);
        Assert.Null(await Communities().FindPlace("Europe", None));
        Assert.Equal(new[] { "Latin America (Region)" }, await BigRegionsOf(creator));
    }

    [Theory]
    [InlineData("Creator")]
    [InlineData("Member")]
    [Trait("Verifies", "CMTY-008")]
    [Trait("Verifies", "PLACE-004")]
    public async Task ACountrysCreatorWhoMovesStaysAndAnybodyElseGoes(string roleOfTheCreator)
    {
        var (creator, neighbor) = (await PlayerFrom("France"), await PlayerFrom("France"));
        await Keeps("France", creator, neighbor);
        await Run($"UPDATE [scores].[Community] SET [OwningUserId] = '{creator}' WHERE [Name] = 'France'");
        await Run($"UPDATE [scores].[CommunityMembership] SET [Role] = '{roleOfTheCreator}' WHERE [UserId] = '{creator}'");

        foreach (var player in new[] { creator, neighbor })
            await Consume(FeatureState.Live, new UserUpdatedEvent(player, "Peru", false, null, "France"));

        Assert.Equal(new[] { creator }, (await Communities().GetCommunityByName("France", None))!.MemberIds);
        Assert.Contains("France", (await Communities().GetCommunities(creator, None)).Select(c => c.CommunityName.ToString()));
        var standing = (await Communities().GetUserRoles(creator, None)).Single(role => role.CommunityName == "France");
        Assert.Equal((CommunityRole.Creator, CommunityPermission.All), (standing.Role, standing.Permissions));
        foreach (var player in new[] { creator, neighbor })
            Assert.Contains("Peru", (await Communities().GetCommunities(player, None)).Select(c => c.CommunityName.ToString()));
    }

    [Theory]
    [InlineData("Step Society", FeatureState.SemiDark)]
    [InlineData("Step Society", FeatureState.Live)]
    [InlineData("France", FeatureState.SemiDark)]
    [InlineData("France", FeatureState.Live)]
    [Trait("Verifies", "CMTY-008")]
    public async Task ACreatorWhoLeavesByHandIsToldNothingAndStays(string name, FeatureState map)
    {
        var creator = await PlayerFrom("Peru");
        await Made("Step Society", creator);
        await Keeps("France", creator);
        await Run($"UPDATE [scores].[Community] SET [OwningUserId] = '{creator}' WHERE [Name] = 'France'");

        await Saga(map, creator).Handle(new LeaveCommunityCommand(name), None);

        Assert.Equal(new[] { creator }, (await Communities().GetCommunityByName(name, None))!.MemberIds);
    }

    [Fact]
    public async Task AtTheFlipThePlayersCommunityMakesWayWithAllItHas()
    {
        var (creator, admin, banned) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var code = Guid.NewGuid();
        var europe = new Community("Europe", creator, CommunityPrivacyType.Public, new[] { creator, admin, banned },
            new[] { new Community.ChannelConfiguration(42, "fr-FR") }, new Dictionary<Guid, DateOnly?> { [code] = null }, false);
        europe.PromoteToAdmin(creator, admin, CommunityPermission.ManageUsers);
        europe.Ban(creator, banned);
        await Communities().SaveCommunity(europe, None);
        await Made("South Africa", creator);
        await Made("Step Society", creator);
        await Made("World", creator);
        await Keeps("Spain", admin);
        await Keeps("Europe (Region)", admin);
        await Keeps("Oregon (Region)", admin);
        var id = await Communities().GetCommunityId("Europe", None);

        await Communities().GivePlacesTheirNames(None);

        var renamed = await Communities().GetCommunityByName("Europe (Community)", None);
        Assert.Equal(id, await Communities().GetCommunityId("Europe (Community)", None));
        Assert.Equal((CommunityRole.Creator, CommunityRole.Admin, CommunityRole.Banned, false),
            (renamed!.RoleOf(creator), renamed.RoleOf(admin), renamed.RoleOf(banned), renamed.IsRegional));
        Assert.Equal(new Community.ChannelConfiguration(42, "fr-FR"), Assert.Single(renamed.Channels));
        Assert.Equal("Europe (Community)", (await Communities().GetCommunityByInviteCode(code, None)).ToString());
        Assert.Equal(new[]
        {
            "Europe", "Europe (Community)", "Oregon", "South Africa (Community)", "Spain", "Step Society", "World"
        }, await Names());
        Assert.True((await Communities().GetCommunityByName("Europe", None))!.IsRegional);
    }

    [Fact]
    public async Task FlippingTwiceChangesNothing()
    {
        await Made("Europe", Guid.NewGuid());
        await Keeps("Europe (Region)", Guid.NewGuid());
        var picked = await Widget("""{"communities":["Europe"],"includeOwnWins":true}""");
        await Communities().GivePlacesTheirNames(None);
        var afterwards = await Widget("""{"communities":["Europe"],"includeOwnWins":true}""");
        var once = await Everything();

        await Communities().GivePlacesTheirNames(None);

        Assert.Equal(once, await Everything());
        Assert.Contains("Europe (Community)", await ConfigOf(picked));
        Assert.Equal("""{"communities":["Europe"],"includeOwnWins":true}""", await ConfigOf(afterwards));
    }

    [Fact]
    public async Task ATakenNewNameDoesNotStopTheFlip()
    {
        await Made("Europe", Guid.NewGuid());
        await Made("europe (community)", Guid.NewGuid());
        await Keeps("Europe (Region)", Guid.NewGuid());

        await Communities().GivePlacesTheirNames(None);

        Assert.Equal(new[] { "Europe", "Europe (Community 2)", "europe (community)" }, await Names());
        Assert.True((await Communities().GetCommunityByName("Europe", None))!.IsRegional);
    }

    [Theory]
    [InlineData("""{"communities":["Europe","Italy"],"includeOwnWins":true,"includeRivals":false}""",
        """{"communities":["Europe (Community)","Italy"],"includeOwnWins":true,"includeRivals":false}""")]
    [InlineData("""{"communities":["Oct\u00F3gono Pump Natal","Europe (Region)","Europe"]}""",
        """{"communities":["Oct\u00F3gono Pump Natal","Europe","Europe (Community)"]}""")]
    [InlineData("""{"communities":["[Object object]", 7, null, "Brazil"]}""", """{"communities":["[Object object]", 7, null, "Brazil"]}""")]
    [InlineData("""{"communities":[]}""", """{"communities":[]}""")]
    [InlineData("""["Europe"]""", """["Europe"]""")]
    [InlineData("", "")]
    public async Task TheWinsWidgetsThatHadItPickedHaveItUnderItsNewName(string before, string after)
    {
        await Made("Europe", Guid.NewGuid());
        await Keeps("Europe (Region)", Guid.NewGuid());
        var wins = await Widget(before);
        var another = await Widget(before, "weekly");

        await Communities().GivePlacesTheirNames(None);

        Assert.Equal(after, await ConfigOf(wins));
        Assert.Equal(before, await ConfigOf(another));
    }

    [Fact]
    public async Task APlaceIsFoundUnderEitherOfItsNamesAndAPlayersCommunityNever()
    {
        await Made("Europe", Guid.NewGuid());
        Assert.Null(await Communities().FindPlace("Europe", None));

        await Keeps("Europe (Region)", Guid.NewGuid());
        Assert.Equal("Europe (Region)", (await Communities().FindPlace("Europe", None)).ToString());

        await Communities().GivePlacesTheirNames(None);
        Assert.Equal("Europe", (await Communities().FindPlace("Europe", None)).ToString());
    }

    [Theory]
    [InlineData("Europe")]
    [InlineData("Europe (Region)")]
    [Trait("Verifies", "PLACE-007")]
    [Trait("Verifies", "VISIBLE-002")]
    [Trait("Verifies", "PLACE-009")]
    public async Task BeingInTheSamePlaceOpensNobodyAndIsNoPeerGroup(string europe)
    {
        var (me, hidden, friend) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        foreach (var place in new[] { europe, "Spain", "Oregon" }) await Keeps(place, me, hidden);
        await Made("Step Society", me, friend);
        ICommunityReader reader = Communities();

        var shared = await reader.GetUserCommunityMembers(me);
        var groups = await reader.GetUserCommunities(me);

        Assert.Equal("Step Society", Assert.Single(shared).Key.ToString());
        Assert.DoesNotContain(hidden, shared.Values.SelectMany(members => members));
        Assert.Equal(new[] { "Spain", "Step Society" }, groups.Select(c => c.CommunityName.ToString()).Order());
    }

    [Fact]
    public async Task TheWinsOfAPlaceAreReadOnlyByWhoeverIsShownPlaces()
    {
        var (me, winner) = (Guid.NewGuid(), Guid.NewGuid());
        var (inEurope, inCommunity) = (Guid.NewGuid(), Guid.NewGuid());
        var highlights = new EFCommunityHighlightRepository(_fixture.DbContextFactory);
        await Keeps("Europe (Region)", me, winner);
        await highlights.AddForUserCommunities(inEurope, winner, MixEnum.Phoenix2, Now, None);
        await Made("Europe", me, winner);
        await highlights.AddForUserCommunities(inCommunity, winner, MixEnum.Phoenix2, Now, None);

        Task<IReadOnlyList<Guid>> Read(string community, bool showsPlaces) =>
            highlights.GetVisibleEventIds(me, new Name[] { community }, showsPlaces, MixEnum.Phoenix2, 20, None);

        Assert.Empty(await Read("Europe (Region)", false));
        Assert.Equal(2, (await Read("Europe (Region)", true)).Count);
        Assert.Equal(new[] { inCommunity }, await Read("Europe", false));
    }

    private async Task<string[]> Names()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<CommunityEntity>().Select(c => c.Name).ToArrayAsync())
            .Order(StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
