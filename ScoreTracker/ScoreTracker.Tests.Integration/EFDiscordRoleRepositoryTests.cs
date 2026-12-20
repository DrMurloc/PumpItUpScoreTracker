using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Communities.Infrastructure;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFDiscordRoleRepositoryTests : IAsyncLifetime
{
    private const ulong Guild = 900;
    private static readonly DateTimeOffset Now = new(2026, 9, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;

    public EFDiscordRoleRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFDiscordRoleRepository Roles() => new(_fixture.DbContextFactory);

    private async Task<Guid> SeedCommunity(string name)
    {
        var owner = Guid.NewGuid();
        var communities = new EFCommunitiesRepository(_fixture.DbContextFactory,
            Mock.Of<IPlayerStatsReader>(), Mock.Of<IScoreReader>(),
            new MemoryCache(new MemoryCacheOptions()),
            Mock.Of<IDateTimeOffsetAccessor>(d => d.Now == Now));

        await communities.SaveCommunity(new Community(Name.From(name), owner,
            CommunityPrivacyType.Public, new[] { owner },
            Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);

        var id = await communities.GetCommunityId(Name.From(name), CancellationToken.None);
        Assert.NotNull(id);
        return id!.Value;
    }

    [Fact]
    public async Task ADesignationRoundTripsThroughAllThreeServerReadsCarryingItsCommunityName()
    {
        var communityId = await SeedCommunity("Arrow Eclipse");
        await Roles().SaveServer(communityId, Guild, "The Murloc Den", Now, CancellationToken.None);

        var byCommunity = await Roles().GetServer(communityId, CancellationToken.None);
        var byGuild = await Roles().GetServersByGuild(Guild, CancellationToken.None);
        var all = await Roles().GetAllServers(CancellationToken.None);

        Assert.NotNull(byCommunity);
        Assert.Equal(Guild, byCommunity!.GuildId);
        Assert.Equal("The Murloc Den", byCommunity.GuildName);
        Assert.Equal("Arrow Eclipse", byCommunity.CommunityName);
        Assert.Equal("Arrow Eclipse", Assert.Single(byGuild).CommunityName);
        Assert.Equal("Arrow Eclipse", Assert.Single(all).CommunityName);
    }

    [Fact]
    public async Task AGuildNobodyDesignatedReadsBackEmptyRatherThanThrowing()
    {
        Assert.Empty(await Roles().GetServersByGuild(Guild, CancellationToken.None));
        Assert.Null(await Roles().GetServer(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task TwoCommunitiesCanDesignateOneGuildAndBothComeBackNamed()
    {
        var korea = await SeedCommunity("Korea");
        var world = await SeedCommunity("World Crew");
        await Roles().SaveServer(korea, Guild, "The Murloc Den", Now, CancellationToken.None);
        await Roles().SaveServer(world, Guild, "The Murloc Den", Now, CancellationToken.None);

        var servers = await Roles().GetServersByGuild(Guild, CancellationToken.None);

        Assert.Equal(new[] { "Korea", "World Crew" },
            servers.Select(s => s.CommunityName).OrderBy(n => n).ToArray());
    }

    [Fact]
    public async Task AnOptOutIsReadBackForItsCommunityAndNobodyElses()
    {
        var mine = await SeedCommunity("Arrow Eclipse");
        var other = await SeedCommunity("Korea");
        var user = Guid.NewGuid();
        await Roles().SaveOptOut(mine, user, Now, CancellationToken.None);

        Assert.Equal(new[] { user }, (await Roles().GetOptedOutUsers(mine, CancellationToken.None)).ToArray());
        Assert.Empty(await Roles().GetOptedOutUsers(other, CancellationToken.None));
    }

    [Fact]
    public async Task OptingOutTwiceIsNotAnError()
    {
        var communityId = await SeedCommunity("Arrow Eclipse");
        var user = Guid.NewGuid();

        await Roles().SaveOptOut(communityId, user, Now, CancellationToken.None);
        await Roles().SaveOptOut(communityId, user, Now.AddMinutes(5), CancellationToken.None);

        Assert.Single(await Roles().GetOptedOutUsers(communityId, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "ROLES-021")]
    public async Task LiftingAnOptOutReportsWhetherThereWasOneToLift()
    {
        var communityId = await SeedCommunity("Arrow Eclipse");
        var user = Guid.NewGuid();
        await Roles().SaveOptOut(communityId, user, Now, CancellationToken.None);

        Assert.True(await Roles().DeleteOptOut(communityId, user, CancellationToken.None));
        Assert.False(await Roles().DeleteOptOut(communityId, user, CancellationToken.None));
        Assert.Empty(await Roles().GetOptedOutUsers(communityId, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "ROLES-024")]
    public async Task DeletingEverythingForACommunityTakesTheOptOutsToo()
    {
        var communityId = await SeedCommunity("Arrow Eclipse");
        var user = Guid.NewGuid();
        await Roles().SaveServer(communityId, Guild, "The Murloc Den", Now, CancellationToken.None);
        await Roles().SaveMapping(communityId, "[P.B] GOLD", 5, CancellationToken.None);
        await Roles().SaveOptOut(communityId, user, Now, CancellationToken.None);

        await Roles().DeleteAllForCommunity(communityId, CancellationToken.None);

        Assert.Null(await Roles().GetServer(communityId, CancellationToken.None));
        Assert.Empty(await Roles().GetMappings(communityId, CancellationToken.None));
        Assert.Empty(await Roles().GetOptedOutUsers(communityId, CancellationToken.None));
    }
}
