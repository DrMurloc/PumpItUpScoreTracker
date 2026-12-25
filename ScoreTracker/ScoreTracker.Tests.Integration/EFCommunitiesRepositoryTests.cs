using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Communities.Infrastructure;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFCommunitiesRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public EFCommunitiesRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFCommunitiesRepository BuildRepository() =>
        new(_fixture.DbContextFactory, Mock.Of<IPlayerStatsReader>(), Mock.Of<IScoreReader>(),
            new MemoryCache(new MemoryCacheOptions()),
            Mock.Of<IDateTimeOffsetAccessor>(d => d.Now == DateTimeOffset.UtcNow));

    [Fact]
    public async Task SaveCommunityPersistsRolesPermissionsAndBans()
    {
        var owner = Guid.NewGuid();
        var admin = Guid.NewGuid();
        var member = Guid.NewGuid();
        var banned = Guid.NewGuid();

        var community = new Community("Roled", owner, CommunityPrivacyType.Private,
            new[] { owner, admin, member, banned }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        community.PromoteToAdmin(owner, admin,
            CommunityPermission.ManageInviteLinks | CommunityPermission.ManageUsers);
        community.Ban(owner, banned);
        community.SetDefaultAdminPermissions(owner, CommunityPermission.ManageInviteLinks);
        community.SetDefaultLanguage(owner, "ko");

        await BuildRepository().SaveCommunity(community, CancellationToken.None);
        var retrieved = await BuildRepository().GetCommunityByName("Roled", CancellationToken.None);

        Assert.NotNull(retrieved);
        Assert.Equal(CommunityRole.Creator, retrieved!.RoleOf(owner));
        Assert.Equal(CommunityRole.Admin, retrieved.RoleOf(admin));
        Assert.Equal(CommunityPermission.ManageInviteLinks | CommunityPermission.ManageUsers,
            retrieved.PermissionsOf(admin));
        Assert.Equal(CommunityRole.Member, retrieved.RoleOf(member));
        Assert.True(retrieved.IsBanned(banned));
        Assert.DoesNotContain(banned, retrieved.MemberIds);
        Assert.Equal(CommunityPermission.ManageInviteLinks, retrieved.DefaultAdminPermissions);
        Assert.Equal("ko", retrieved.DefaultLanguage);
    }

    [Fact]
    public async Task SaveCommunityAndGetCommunityByNameRoundTripPreservesMembersAndInvites()
    {
        var ownerId = Guid.NewGuid();
        var member = Guid.NewGuid();
        var inviteCode = Guid.NewGuid();

        var community = new Community(
            name: "Test Community",
            ownerId: ownerId,
            privacyType: CommunityPrivacyType.PublicWithCode,
            memberIds: new[] { ownerId, member },
            channels: Array.Empty<Community.ChannelConfiguration>(),
            inviteCodes: new Dictionary<Guid, DateOnly?> { [inviteCode] = null },
            isRegional: false);

        await BuildRepository().SaveCommunity(community, CancellationToken.None);

        var retrieved = await BuildRepository().GetCommunityByName("Test Community", CancellationToken.None);

        Assert.NotNull(retrieved);
        Assert.Equal("Test Community", (string)retrieved!.Name);
        Assert.Equal(ownerId, retrieved.OwnerId);
        Assert.Equal(CommunityPrivacyType.PublicWithCode, retrieved.PrivacyType);
        Assert.False(retrieved.IsRegional);
        Assert.Equal(2, retrieved.MemberIds.Count);
        Assert.Contains(ownerId, retrieved.MemberIds);
        Assert.Contains(member, retrieved.MemberIds);
        Assert.True(retrieved.InviteCodes.ContainsKey(inviteCode));
    }

    [Fact]
    public async Task GetCommunityByInviteCodeResolvesToTheCommunityName()
    {
        var inviteCode = Guid.NewGuid();
        var community = new Community("Invited", Guid.NewGuid(), CommunityPrivacyType.Private,
            Array.Empty<Guid>(), Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?> { [inviteCode] = null }, isRegional: false);

        await BuildRepository().SaveCommunity(community, CancellationToken.None);

        var name = await BuildRepository().GetCommunityByInviteCode(inviteCode, CancellationToken.None);

        Assert.NotNull(name);
        Assert.Equal("Invited", (string)name!);
    }

    [Fact]
    public async Task GetCommunityByInviteCodeReturnsNullForUnknownCode()
    {
        var name = await BuildRepository()
            .GetCommunityByInviteCode(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(name);
    }

    [Fact]
    [Trait("Verifies", "CMTY-010")]
    [Trait("Verifies", "MEMBERS-018")]
    public async Task ACodeTakenOffACommunityStopsResolvingWhileItsMembersChannelsAndOtherCodesStay()
    {
        var owner = Guid.NewGuid();
        var joinedByIt = Guid.NewGuid();
        var revoked = Guid.NewGuid();
        var other = Guid.NewGuid();
        await BuildRepository().SaveCommunity(new Community("Step Club", owner, CommunityPrivacyType.Private,
            new[] { owner, joinedByIt }, new[] { new Community.ChannelConfiguration(42) },
            new Dictionary<Guid, DateOnly?> { [revoked] = null, [other] = null }, false), CancellationToken.None);
        var community = await BuildRepository().GetCommunityByName("Step Club", CancellationToken.None);

        community!.InviteCodes.Remove(revoked);
        await BuildRepository().SaveCommunity(community, CancellationToken.None);

        Assert.Null(await BuildRepository().GetCommunityByInviteCode(revoked, CancellationToken.None));
        Assert.NotNull(await BuildRepository().GetCommunityByInviteCode(other, CancellationToken.None));
        var after = await BuildRepository().GetCommunityByName("Step Club", CancellationToken.None);
        Assert.Contains(joinedByIt, after!.MemberIds);
        Assert.Equal(42ul, Assert.Single(after.Channels).ChannelId);
    }

    [Fact]
    public async Task SaveCommunityDiffsMembershipReplacingOldRowsWithNew()
    {
        var oldOwner = Guid.NewGuid();
        var newOwner = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveCommunity(new Community("MyClub", oldOwner, CommunityPrivacyType.Private,
            new[] { oldOwner }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);
        await writer.SaveCommunity(new Community("MyClub", newOwner, CommunityPrivacyType.Public,
            new[] { newOwner }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), true), CancellationToken.None);

        var retrieved = await BuildRepository().GetCommunityByName("MyClub", CancellationToken.None);

        Assert.NotNull(retrieved);
        Assert.Equal(newOwner, retrieved!.OwnerId);
        Assert.Equal(CommunityPrivacyType.Public, retrieved.PrivacyType);
        Assert.True(retrieved.IsRegional);
        Assert.Single(retrieved.MemberIds);
        Assert.Contains(newOwner, retrieved.MemberIds);
        Assert.DoesNotContain(oldOwner, retrieved.MemberIds);
    }

    [Fact]
    [Trait("Verifies", "CMTY-001")]
    public async Task GetCommunitiesReturnsCommunitiesTheUserIsMemberOf()
    {
        var user = Guid.NewGuid();
        var otherUser = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveCommunity(new Community("Alpha", user, CommunityPrivacyType.Public,
            new[] { user, otherUser }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);
        await writer.SaveCommunity(new Community("Beta", user, CommunityPrivacyType.Private,
            new[] { user }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);
        await writer.SaveCommunity(new Community("Gamma", otherUser, CommunityPrivacyType.Public,
            new[] { otherUser }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);

        var userCommunities = (await BuildRepository().GetCommunities(user, CancellationToken.None)).ToList();

        Assert.Equal(2, userCommunities.Count);
        Assert.Contains(userCommunities, c => (string)c.CommunityName == "Alpha");
        Assert.Contains(userCommunities, c => (string)c.CommunityName == "Beta");
        Assert.DoesNotContain(userCommunities, c => (string)c.CommunityName == "Gamma");
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-009")]
    public async Task ABanEndsBelongingButNotTheRowTheUnbanMachineryNeeds()
    {
        var owner = Guid.NewGuid();
        var banned = Guid.NewGuid();
        var writer = BuildRepository();
        var community = new Community("Clubhouse", owner, CommunityPrivacyType.Public,
            new[] { owner, banned }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        community.Ban(owner, banned);
        await writer.SaveCommunity(community, CancellationToken.None);

        var belongs = await BuildRepository().GetCommunities(banned, CancellationToken.None);
        var holds = await BuildRepository().GetUserRoles(banned, CancellationToken.None);

        Assert.DoesNotContain(belongs, c => (string)c.CommunityName == "Clubhouse");
        var row = Assert.Single(holds, r => (string)r.CommunityName == "Clubhouse");
        Assert.Equal(CommunityRole.Banned, row.Role);
    }

    [Theory]
    [InlineData("Creator", false, CommunityRole.Member, CommunityPermission.None)]
    [InlineData("Member", true, CommunityRole.Creator, CommunityPermission.All)]
    public async Task StandingFollowsTheOwningRowRatherThanTheSeatsRoleString(string seatRole, bool ownsIt,
        CommunityRole expectedRole, CommunityPermission expectedPermissions)
    {
        var owner = Guid.NewGuid();
        var subject = Guid.NewGuid();
        await BuildRepository().SaveCommunity(new Community("Divergent", owner, CommunityPrivacyType.Public,
                new[] { owner, subject }, Array.Empty<Community.ChannelConfiguration>(),
                new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);

        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            var community = await database.Set<CommunityEntity>()
                .SingleAsync(c => c.Name == "Divergent");
            if (ownsIt) community.OwningUserId = subject;

            var seat = await database.Set<CommunityMembershipEntity>()
                .SingleAsync(m => m.CommunityId == community.Id && m.UserId == subject);
            seat.Role = seatRole;
            seat.Permissions = (int)CommunityPermission.All;
            await database.SaveChangesAsync();
        }

        var rows = await BuildRepository().GetUserRoles(subject, CancellationToken.None);
        var aggregate = await BuildRepository().GetCommunityByName("Divergent", CancellationToken.None);

        var row = Assert.Single(rows, r => (string)r.CommunityName == "Divergent");
        Assert.Equal(expectedRole, row.Role);
        Assert.Equal(expectedPermissions, row.Permissions);
        Assert.Equal(aggregate!.RoleOf(subject), row.Role);
        Assert.Equal(aggregate.PermissionsOf(subject), row.Permissions);
    }

    [Fact]
    [Trait("Verifies", "CMTY-001")]
    public async Task GetPublicCommunitiesReturnsOnlyPublicAndPublicWithCodeCommunities()
    {
        var owner = Guid.NewGuid();
        var writer = BuildRepository();
        await writer.SaveCommunity(new Community("PublicOne", owner, CommunityPrivacyType.Public,
            new[] { owner }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);
        await writer.SaveCommunity(new Community("PublicWithCodeOne", owner, CommunityPrivacyType.PublicWithCode,
            new[] { owner }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);
        await writer.SaveCommunity(new Community("PrivateOne", owner, CommunityPrivacyType.Private,
            new[] { owner }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);

        var publicCommunities = (await BuildRepository().GetPublicCommunities(CancellationToken.None)).ToList();

        Assert.Equal(2, publicCommunities.Count);
        Assert.Contains(publicCommunities, c => (string)c.CommunityName == "PublicOne");
        Assert.Contains(publicCommunities, c => (string)c.CommunityName == "PublicWithCodeOne");
        Assert.DoesNotContain(publicCommunities, c => (string)c.CommunityName == "PrivateOne");
    }

    [Fact]
    [Trait("Verifies", "CMTY-007")]
    public async Task ConcurrentJoinsAllSurvive()
    {
        var owner = Guid.NewGuid();
        await BuildRepository().SaveCommunity(new Community("World", owner, CommunityPrivacyType.Public,
            new[] { owner }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);

        var joiners = Enumerable.Range(0, 12).Select(_ => Guid.NewGuid()).ToArray();
        await Task.WhenAll(joiners.Select(id =>
            BuildRepository().AddMembership("World", id, CancellationToken.None)));

        var world = await BuildRepository().GetCommunityByName("World", CancellationToken.None);
        Assert.NotNull(world);
        foreach (var joiner in joiners) Assert.Contains(joiner, world!.MemberIds);
        Assert.Contains(owner, world!.MemberIds);
    }

    [Fact]
    [Trait("Verifies", "VISIBLE-002")]
    public async Task GetUserCommunityMembersReadsYourUserCreatedCommunitiesInOneGoWithoutBansOrWorld()
    {
        var me = Guid.NewGuid();
        var mate = Guid.NewGuid();
        var banned = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var repository = BuildRepository();

        var crew = new Community("Crew", me, CommunityPrivacyType.Public, new[] { me, mate, banned },
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false);
        crew.Ban(me, banned);
        await repository.SaveCommunity(crew, CancellationToken.None);
        await repository.SaveCommunity(new Community("Doubles Club", mate, CommunityPrivacyType.Private,
            new[] { mate, me }, Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(),
            false), CancellationToken.None);
        await repository.SaveCommunity(new Community("Elsewhere", stranger, CommunityPrivacyType.Public,
            new[] { stranger, mate }, Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(),
            false), CancellationToken.None);
        await repository.SaveCommunity(new Community("World", me, CommunityPrivacyType.Public,
            new[] { me, stranger }, Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(),
            false), CancellationToken.None);
        await repository.SaveCommunity(new Community("Narnia", me, CommunityPrivacyType.Public,
            new[] { me, stranger }, Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(),
            true), CancellationToken.None);

        var members = await ((ICommunityReader)BuildRepository()).GetUserCommunityMembers(me, CancellationToken.None);

        Assert.Equal(new[] { "Crew", "Doubles Club" }, members.Keys.Select(k => k.ToString()).OrderBy(k => k));
        Assert.Equal(new[] { mate, me }.OrderBy(g => g), members[Name.From("Crew")].OrderBy(g => g));
        Assert.DoesNotContain(banned, members[Name.From("Crew")]);
        Assert.Equal(new[] { mate, me }.OrderBy(g => g), members[Name.From("Doubles Club")].OrderBy(g => g));
    }

    [Fact]
    public async Task EveryCommunityAPlayerMadeIsReadWithItsMembersAndNeitherBansNorWorldNorACountrys()
    {
        var me = Guid.NewGuid();
        var mate = Guid.NewGuid();
        var banned = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var repository = BuildRepository();
        var crew = new Community("Example Crew", me, CommunityPrivacyType.Private, new[] { me, mate, banned },
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false);
        crew.Ban(me, banned);
        await repository.SaveCommunity(crew, CancellationToken.None);
        foreach (var (name, isRegional) in new[] { ("Elsewhere", false), ("World", false), ("Narnia", true) })
            await repository.SaveCommunity(new Community(name, stranger, CommunityPrivacyType.Public,
                new[] { stranger, banned }, Array.Empty<Community.ChannelConfiguration>(),
                new Dictionary<Guid, DateOnly?>(), isRegional), CancellationToken.None);

        var communities = await ((ICommunityReader)BuildRepository()).GetPlayerMadeCommunities(null,
            CancellationToken.None);
        var mine = await ((ICommunityReader)BuildRepository()).GetPlayerMadeCommunities(mate, CancellationToken.None);

        Assert.Equal(new[] { new[] { me, mate }.Order(), new[] { stranger, banned }.Order() }.OrderBy(m => m.First()),
            communities.Select(c => c.Members.Order()).OrderBy(m => m.First()));
        Assert.Equal(new[] { me, mate }.Order(), Assert.Single(mine).Members.Order());
        Assert.Contains(communities, c => c.Id == mine[0].Id);
        Assert.Empty(await ((ICommunityReader)BuildRepository()).GetPlayerMadeCommunities(Guid.NewGuid(),
            CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-005")]
    public async Task APrivateCommunitysNameIsReadByItsMembersAlone()
    {
        var (owner, member, banned, stranger) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var repository = BuildRepository();
        var crew = new Community("Example Crew", owner, CommunityPrivacyType.Private, new[] { owner, member, banned },
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false);
        crew.Ban(owner, banned);
        await repository.SaveCommunity(crew, CancellationToken.None);
        foreach (var (name, privacy) in new[]
                     { ("Step Club", CommunityPrivacyType.PublicWithCode), ("Not Asked For", CommunityPrivacyType.Public) })
            await repository.SaveCommunity(new Community(name, owner, privacy, new[] { owner },
                Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false), CancellationToken.None);
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        var ids = await database.Set<CommunityEntity>().Where(c => c.Name != "Not Asked For").Select(c => c.Id).ToListAsync();

        async Task<IEnumerable<string>> ReadBy(Guid? viewer)
        {
            return (await ((ICommunityReader)repository).GetNamesReadBy(viewer, ids)).Values.Select(name => (string)name).Order();
        }

        Assert.Equal(new[] { "Example Crew", "Step Club" }, await ReadBy(owner));
        Assert.Equal(new[] { "Example Crew", "Step Club" }, await ReadBy(member));
        Assert.Equal(new[] { "Step Club" }, await ReadBy(banned));
        Assert.Equal(new[] { "Step Club" }, await ReadBy(stranger));
        Assert.Equal(new[] { "Step Club" }, await ReadBy(null));
    }

    [Fact]
    [Trait("Verifies", "CMTY-007")]
    [Trait("Verifies", "MEMBERS-009")]
    public async Task AddMembershipIsANoOpForAnExistingMemberOrABannedUser()
    {
        var owner = Guid.NewGuid();
        var member = Guid.NewGuid();
        var banned = Guid.NewGuid();
        var community = new Community("Guarded", owner, CommunityPrivacyType.Public,
            new[] { owner, member, banned }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        community.Ban(owner, banned);
        await BuildRepository().SaveCommunity(community, CancellationToken.None);

        Assert.False(await BuildRepository().AddMembership("Guarded", member, CancellationToken.None));
        Assert.False(await BuildRepository().AddMembership("Guarded", banned, CancellationToken.None));

        var retrieved = await BuildRepository().GetCommunityByName("Guarded", CancellationToken.None);
        Assert.True(retrieved!.IsBanned(banned));
        Assert.DoesNotContain(banned, retrieved.MemberIds);
        Assert.Equal(CommunityRole.Member, retrieved.RoleOf(member));
    }

    [Fact]
    [Trait("Verifies", "CMTY-008")]
    public async Task RemoveMembershipDropsTheMemberButKeepsBansAndTheCreatorSeat()
    {
        var owner = Guid.NewGuid();
        var member = Guid.NewGuid();
        var banned = Guid.NewGuid();
        var community = new Community("Leavers", owner, CommunityPrivacyType.Public,
            new[] { owner, member, banned }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        community.Ban(owner, banned);
        await BuildRepository().SaveCommunity(community, CancellationToken.None);

        await BuildRepository().RemoveMembership("Leavers", member, CancellationToken.None);
        await BuildRepository().RemoveMembership("Leavers", banned, CancellationToken.None);
        await BuildRepository().RemoveMembership("Leavers", owner, CancellationToken.None);

        var retrieved = await BuildRepository().GetCommunityByName("Leavers", CancellationToken.None);
        Assert.DoesNotContain(member, retrieved!.MemberIds);
        Assert.True(retrieved.IsBanned(banned));
        Assert.Equal(CommunityRole.Creator, retrieved.RoleOf(owner));
    }

    [Fact]
    public async Task GetMembersLeavesOutTheBanned()
    {
        var owner = Guid.NewGuid();
        var member = Guid.NewGuid();
        var banned = Guid.NewGuid();
        var community = new Community("Bouncer", owner, CommunityPrivacyType.Public,
            new[] { owner, member, banned }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        community.Ban(owner, banned);
        await BuildRepository().SaveCommunity(community, CancellationToken.None);

        ICommunityReader reader = BuildRepository();
        var members = (await reader.GetMembers("Bouncer", CancellationToken.None)).OrderBy(id => id).ToArray();

        Assert.Equal(new[] { owner, member }.OrderBy(id => id), members);
    }
}
