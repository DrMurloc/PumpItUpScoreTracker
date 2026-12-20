using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using MediatR;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class DiscordRoleSagaTests
{
    private const ulong Guild = 900;
    private const ulong Snowflake = 42;
    private const ulong BronzeRole = 1;
    private const ulong GoldRole = 2;
    private const ulong BreakerRole = 3;
    private const ulong AboveBotRole = 9;

    private static readonly Guid CommunityId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTimeOffset Now = new(2026, 9, 9, 12, 0, 0, TimeSpan.Zero);

    private readonly Mock<IBotClient> _bot = new();
    private readonly Mock<ICommunityRepository> _communities = new();
    private readonly Mock<IDiscordRoleRepository> _roles = new();
    private readonly Mock<ITitleRepository> _titles = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IMediator> _mediator = new();

    public DiscordRoleSagaTests()
    {
        _roles.Setup(r => r.GetServer(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommunityDiscordServerRecord(CommunityId, Guild, "Arrow Eclipse", Now));
        _roles.Setup(r => r.GetMappings(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityTitleRoleRecord("[P.B] BRONZE", BronzeRole),
                new CommunityTitleRoleRecord("[P.B] GOLD", GoldRole),
                new CommunityTitleRoleRecord("[PHOENIX] SINGLE BOSS BREAKER", BreakerRole)
            });
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityDiscordGrantRecord>());
        _roles.Setup(r => r.GetGrantsForUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityDiscordGrantRecord>());
        OptedOut(false);

        _bot.Setup(b => b.GetGuildRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BotGuildRole(BronzeRole, "@Bronze", null, null),
                new BotGuildRole(GoldRole, "@Gold", null, null),
                new BotGuildRole(BreakerRole, "@Boss Breaker", null, null),
                new BotGuildRole(AboveBotRole, "@Moderator", null, BotRoleBlockedReason.AboveBot)
            });
        _bot.Setup(b => b.GetMemberRoles(Guild, Snowflake, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ulong>());
        AlreadyHolds();

        InCommunity(CommunityRole.Member);
        HasDiscordLinked();
        Holds("[P.B] BRONZE");
    }

    private void InCommunity(CommunityRole? role)
    {
        _communities.Setup(c => c.GetMemberRoles(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(role == null
                ? Array.Empty<CommunityMemberRoleRecord>()
                : new[] { new CommunityMemberRoleRecord(UserId, role.Value) });
    }

    private void HasDiscordLinked(bool linked = true)
    {
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), "Discord",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(linked
                ? new Dictionary<Guid, string> { [UserId] = Snowflake.ToString() }
                : new Dictionary<Guid, string>());
    }

    private void Holds(params string[] titles)
    {
        _titles.Setup(t => t.GetUsersWithTitles(MixEnum.Phoenix2, It.IsAny<IEnumerable<Name>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(titles.Select(t =>
                new TitleAchievedRecord(UserId, Name.From(t), ParagonLevel.None)));
    }

    private void AlreadyHolds(params ulong[] roleIds)
    {
        _bot.Setup(b => b.GetMemberRoles(Guild, Snowflake, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roleIds);
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<ulong, IReadOnlyCollection<ulong>> { [Snowflake] = roleIds });
    }

    private void OptedOut(bool optedOut = true) =>
        _roles.Setup(r => r.GetOptedOutUsers(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(optedOut ? new HashSet<Guid> { UserId } : new HashSet<Guid>());

    private void NotInTheServer()
    {
        _bot.Setup(b => b.GetMemberRoles(Guild, Snowflake, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<ulong>?)null);
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<ulong, IReadOnlyCollection<ulong>>());
    }

    private DiscordRoleSaga Saga() => new(_roles.Object, _communities.Object, _titles.Object,
        _users.Object, _bot.Object, _mediator.Object, FakeDateTime.At(Now).Object,
        NullLogger<DiscordRoleSaga>.Instance);

    private void VerifyGranted(ulong roleId, Times times) =>
        _bot.Verify(b => b.AddRole(Guild, Snowflake, roleId, It.IsAny<CancellationToken>()), times);

    private void VerifyRevoked(ulong roleId, Times times) =>
        _bot.Verify(b => b.RemoveRole(Guild, Snowflake, roleId, It.IsAny<CancellationToken>()), times);

    private void VerifyNothingWritten()
    {
        _bot.Verify(b => b.AddRole(It.IsAny<ulong>(), It.IsAny<ulong>(), It.IsAny<ulong>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _bot.Verify(b => b.RemoveRole(It.IsAny<ulong>(), It.IsAny<ulong>(), It.IsAny<ulong>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-010")]
    public async Task AMemberWhoQualifiesGetsTheRoleAndIsRemembered()
    {
        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(BronzeRole, Times.Once());
        _roles.Verify(r => r.SaveGrant(CommunityId, UserId, Snowflake, Now, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-010")]
    public async Task LeavingTheCommunityTakesTheRoleBack()
    {
        InCommunity(null);
        AlreadyHolds(BronzeRole);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
        _roles.Verify(r => r.DeleteGrant(CommunityId, UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-010")]
    public async Task ABannedMemberIsNotAMember()
    {
        InCommunity(CommunityRole.Banned);
        AlreadyHolds(BronzeRole);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
    }

    [Fact]
    public async Task NotBeingInTheServerWritesNothingAtAll()
    {
        NotInTheServer();

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyNothingWritten();
    }

    [Fact]
    public async Task NoLinkedDiscordAndNoPriorGrantIsANoOp()
    {
        HasDiscordLinked(false);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyNothingWritten();
        _roles.Verify(r => r.SaveGrant(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ulong>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-013")]
    public async Task UnlinkingDiscordStripsTheRoleUsingTheRememberedAccount()
    {
        HasDiscordLinked(false);
        AlreadyHolds(BronzeRole);
        _roles.Setup(r => r.GetGrantsForUser(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
        _roles.Verify(r => r.DeleteGrant(CommunityId, UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-010")]
    public async Task LosingNothingButTheTitleStillTakesTheRole()
    {
        Holds();
        AlreadyHolds(BronzeRole);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
    }

    [Fact]
    [Trait("Verifies", "ROLES-011")]
    public async Task ClimbingAPumbilityLadderSwapsTheRoleRatherThanStacking()
    {
        Holds("[P.B] BRONZE", "[P.B] GOLD");
        AlreadyHolds(BronzeRole);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(GoldRole, Times.Once());
        VerifyRevoked(BronzeRole, Times.Once());
    }

    [Fact]
    [Trait("Verifies", "ROLES-011")]
    public async Task TitlesOffALadderStackWithTheGem()
    {
        Holds("[P.B] GOLD", "[PHOENIX] SINGLE BOSS BREAKER");

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(GoldRole, Times.Once());
        VerifyGranted(BreakerRole, Times.Once());
        VerifyRevoked(BronzeRole, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "ROLES-012")]
    public async Task ARoleTheBotCannotAssignIsSkippedRatherThanAttempted()
    {
        _roles.Setup(r => r.GetMappings(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityTitleRoleRecord("[P.B] BRONZE", AboveBotRole) });

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(AboveBotRole, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "ROLES-012")]
    public async Task ARoleThatBecameUnassignableIsKeptNotStripped()
    {
        _bot.Setup(b => b.GetGuildRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new BotGuildRole(BronzeRole, "@Bronze", null, BotRoleBlockedReason.AboveBot),
                new BotGuildRole(GoldRole, "@Gold", null, null),
                new BotGuildRole(BreakerRole, "@Boss Breaker", null, null)
            });
        AlreadyHolds(BronzeRole);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Never());
        VerifyGranted(BronzeRole, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "ROLES-016")]
    public async Task OneMemberDiscordRefusesDoesNotEndTheCommunityPass()
    {
        var second = Guid.Parse("99999999-9999-9999-9999-999999999999");
        const ulong secondSnowflake = 43;
        _communities.Setup(c => c.GetMemberRoles(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityMemberRoleRecord(UserId, CommunityRole.Member),
                new CommunityMemberRoleRecord(second, CommunityRole.Member)
            });
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), "Discord",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>
            {
                [UserId] = Snowflake.ToString(), [second] = secondSnowflake.ToString()
            });
        _titles.Setup(t => t.GetUsersWithTitles(MixEnum.Phoenix2, It.IsAny<IEnumerable<Name>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new TitleAchievedRecord(UserId, Name.From("[P.B] BRONZE"), ParagonLevel.None),
                new TitleAchievedRecord(second, Name.From("[P.B] BRONZE"), ParagonLevel.None)
            });
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<ulong, IReadOnlyCollection<ulong>>
            {
                [Snowflake] = Array.Empty<ulong>(), [secondSnowflake] = Array.Empty<ulong>()
            });
        _bot.Setup(b => b.AddRole(Guild, Snowflake, BronzeRole, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Missing Permissions"));

        var result = await Saga().ReconcileCommunity(CommunityId, CancellationToken.None);

        _bot.Verify(b => b.AddRole(Guild, secondSnowflake, BronzeRole, It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Equal(new DiscordRolePassResult(1, 1), result);
    }

    [Fact]
    [Trait("Verifies", "ROLES-016")]
    public async Task ARefusalTheWholeServerSharesIsReportedAndStopsThePass()
    {
        TwoEligibleMembers();
        _bot.Setup(b => b.AddRole(Guild, It.IsAny<ulong>(), BronzeRole, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DiscordRoleRefusedException(BotRoleRefusal.NoAccess, 50001));

        var result = await Saga().ReconcileCommunity(CommunityId, CancellationToken.None);

        Assert.Equal(new DiscordRolePassResult(0, 1, BotRoleRefusal.NoAccess, 50001), result);
        _bot.Verify(b => b.AddRole(Guild, It.IsAny<ulong>(), BronzeRole, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-016")]
    public async Task ARefusalAboutOneMemberIsCountedAndThePassGoesOn()
    {
        TwoEligibleMembers();
        _bot.Setup(b => b.AddRole(Guild, Snowflake, BronzeRole, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DiscordRoleRefusedException(BotRoleRefusal.MemberGone, 10007));

        var result = await Saga().ReconcileCommunity(CommunityId, CancellationToken.None);

        Assert.Equal(new DiscordRolePassResult(1, 1), result);
        _bot.Verify(b => b.AddRole(Guild, SecondSnowflake, BronzeRole, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private const ulong SecondSnowflake = 43;

    private void TwoEligibleMembers()
    {
        var second = Guid.Parse("99999999-9999-9999-9999-999999999999");
        _communities.Setup(c => c.GetMemberRoles(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityMemberRoleRecord(UserId, CommunityRole.Member),
                new CommunityMemberRoleRecord(second, CommunityRole.Member)
            });
        _users.Setup(u => u.GetExternalLogins(It.IsAny<IEnumerable<Guid>>(), "Discord",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>
            {
                [UserId] = Snowflake.ToString(), [second] = SecondSnowflake.ToString()
            });
        _titles.Setup(t => t.GetUsersWithTitles(MixEnum.Phoenix2, It.IsAny<IEnumerable<Name>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new TitleAchievedRecord(UserId, Name.From("[P.B] BRONZE"), ParagonLevel.None),
                new TitleAchievedRecord(second, Name.From("[P.B] BRONZE"), ParagonLevel.None)
            });
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<ulong, IReadOnlyCollection<ulong>>
            {
                [Snowflake] = Array.Empty<ulong>(), [SecondSnowflake] = Array.Empty<ulong>()
            });
    }

    [Fact]
    [Trait("Verifies", "ROLES-009")]
    public async Task RevokingARoleRefusesWhenTheServerCannotBeRead()
    {
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<ulong, IReadOnlyCollection<ulong>>?)null);

        await Assert.ThrowsAsync<DiscordUnreachableException>(() =>
            Saga().RevokeRole(CommunityId, BronzeRole, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "ROLES-013")]
    public async Task SomebodyInTheCommunityHoldingNothingIsNotRememberedAsAHolder()
    {
        Holds();

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        _roles.Verify(r => r.SaveGrant(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ulong>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-013")]
    public async Task SomebodyNotInTheServerIsNotRememberedAsAHolder()
    {
        NotInTheServer();

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        _roles.Verify(r => r.SaveGrant(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ulong>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ASweepWritesNothingForMembersItHasNothingToSay()
    {
        Holds();
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityDiscordGrantRecord>());

        await Saga().ReconcileCommunity(CommunityId, CancellationToken.None);

        _roles.Verify(r => r.DeleteGrant(It.IsAny<Guid>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _roles.Verify(r => r.SaveGrant(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ulong>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-012")]
    public async Task AnUnmanagedRoleTheMemberHoldsIsLeftAlone()
    {
        const ulong somebodyElses = 777;
        AlreadyHolds(BronzeRole, somebodyElses);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyRevoked(somebodyElses, Times.Never());
    }

    [Fact]
    public async Task AMemberAlreadyCorrectCostsNoWrites()
    {
        AlreadyHolds(BronzeRole);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyNothingWritten();
    }

    [Fact]
    [Trait("Verifies", "ROLES-012")]
    public async Task AMappingForAnUnknownTitleIsIgnored()
    {
        _roles.Setup(r => r.GetMappings(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityTitleRoleRecord("A TITLE THAT NEVER SHIPPED", BronzeRole) });
        Holds("A TITLE THAT NEVER SHIPPED");

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(BronzeRole, Times.Never());
    }

    [Fact]
    public async Task ACommunityWithNoServerDoesNothing()
    {
        _roles.Setup(r => r.GetServer(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CommunityDiscordServerRecord?)null);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyNothingWritten();
        _bot.Verify(b => b.GetGuildRoles(It.IsAny<ulong>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ACommunityWithNoMappingsDoesNothing()
    {
        _roles.Setup(r => r.GetMappings(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityTitleRoleRecord>());

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyNothingWritten();
    }

    [Fact]
    [Trait("Verifies", "ROLES-016")]
    public async Task AGuildTheBotCannotSeeStripsNobodyAndForgetsNobody()
    {
        _bot.Setup(b => b.GetGuildRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BotGuildRole>());
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<ulong, IReadOnlyCollection<ulong>>?)null);
        _bot.Setup(b => b.GetMemberRoles(Guild, Snowflake, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<ulong>?)null);
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });

        await Assert.ThrowsAsync<DiscordUnreachableException>(() =>
            Saga().ReconcileCommunity(CommunityId, CancellationToken.None));
        await Assert.ThrowsAsync<DiscordUnreachableException>(() =>
            Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None));

        VerifyNothingWritten();
        _roles.Verify(r => r.DeleteGrant(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-012")]
    public async Task AMappingPointingAtADeletedRoleIsSkipped()
    {
        _bot.Setup(b => b.GetGuildRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new BotGuildRole(GoldRole, "@Gold", null, null) });

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(BronzeRole, Times.Never());
        VerifyRevoked(BronzeRole, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "ROLES-013")]
    public async Task TheSweepVisitsPeopleWhoAreNoLongerMembers()
    {
        InCommunity(null);
        AlreadyHolds(BronzeRole);
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });

        await Saga().ReconcileCommunity(CommunityId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
    }

    [Fact]
    public async Task ASweepReadsTitlesAndTheServerRosterOnceEach()
    {
        InCommunity(CommunityRole.Member);
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });

        await Saga().ReconcileCommunity(CommunityId, CancellationToken.None);

        _titles.Verify(t => t.GetCompletedTitles(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _titles.Verify(t => t.GetUsersWithTitles(MixEnum.Phoenix2, It.IsAny<IEnumerable<Name>>(),
            It.IsAny<CancellationToken>()), Times.Once);
        _bot.Verify(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()), Times.Once);
        _bot.Verify(b => b.GetMemberRoles(It.IsAny<ulong>(), It.IsAny<ulong>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _roles.Verify(r => r.GetOptedOutUsers(CommunityId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SettlingOneMemberDoesNotDownloadTheWholeServer()
    {
        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        _bot.Verify(b => b.GetMemberRoles(Guild, Snowflake, It.IsAny<CancellationToken>()), Times.Once);
        _bot.Verify(b => b.GetGuildMemberRoles(It.IsAny<ulong>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-018")]
    public async Task ASweepReportsItsWholeWorkListBeforeItStarts()
    {
        InCommunity(CommunityRole.Member);
        var reports = new List<DiscordRoleProgress>();

        await Saga().ReconcileCommunity(CommunityId, CancellationToken.None,
            new Progress<DiscordRoleProgress>(reports.Add));

        await Task.Delay(50);
        Assert.NotEmpty(reports);
        Assert.Equal(0, reports[0].Done);
        Assert.All(reports, r => Assert.Equal(reports[0].Total, r.Total));
        Assert.Equal(reports[0].Total, reports[^1].Done);
    }

    [Fact]
    [Trait("Verifies", "ROLES-009")]
    public async Task RevokingOneRoleCountsOnlyItsHoldersAndReadsTheRosterOnce()
    {
        var other = Guid.Parse("88888888-8888-8888-8888-888888888888");
        const ulong otherSnowflake = 43;
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now),
                new CommunityDiscordGrantRecord(CommunityId, other, otherSnowflake, Now)
            });
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<ulong, IReadOnlyCollection<ulong>>
            {
                [Snowflake] = new[] { BronzeRole },
                [otherSnowflake] = Array.Empty<ulong>()
            });

        var reports = new List<DiscordRoleProgress>();
        await Saga().RevokeRole(CommunityId, BronzeRole, CancellationToken.None,
            new Progress<DiscordRoleProgress>(reports.Add));

        await Task.Delay(50);
        VerifyRevoked(BronzeRole, Times.Once());
        _bot.Verify(b => b.RemoveRole(Guild, otherSnowflake, It.IsAny<ulong>(),
            It.IsAny<CancellationToken>()), Times.Never);
        _bot.Verify(b => b.GetMemberRoles(It.IsAny<ulong>(), It.IsAny<ulong>(),
            It.IsAny<CancellationToken>()), Times.Never);
        Assert.Equal(1, reports[0].Total);
    }

    [Fact]
    [Trait("Verifies", "ROLES-012")]
    public async Task TheWorkListSkipsMembersAPassCouldNotPossiblyChange()
    {
        var unlinked = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        _communities.Setup(c => c.GetMemberRoles(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityMemberRoleRecord(UserId, CommunityRole.Member),
                new CommunityMemberRoleRecord(unlinked, CommunityRole.Member)
            });

        var reports = new List<DiscordRoleProgress>();
        await Saga().ReconcileCommunity(CommunityId, CancellationToken.None,
            new Progress<DiscordRoleProgress>(reports.Add));

        await Task.Delay(50);
        Assert.Equal(1, reports[0].Total);
    }

    [Fact]
    [Trait("Verifies", "ROLES-013")]
    public async Task SomebodyWhoLeftIsStillOnTheWorkList()
    {
        InCommunity(null);
        AlreadyHolds(BronzeRole);
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });

        await Saga().ReconcileCommunity(CommunityId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
    }

    [Fact]
    [Trait("Verifies", "ROLES-019")]
    public async Task RevokingAllTakesEveryManagedRoleAndForgetsTheCommunity()
    {
        AlreadyHolds(BronzeRole, GoldRole);
        _roles.Setup(r => r.GetGrants(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });

        await Saga().RevokeAll(CommunityId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
        VerifyRevoked(GoldRole, Times.Once());
        _roles.Verify(r => r.DeleteGrantsForCommunity(CommunityId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PurgingAnAccountStripsItsRolesWithoutReadingItsLogin()
    {
        AlreadyHolds(BronzeRole);
        _roles.Setup(r => r.GetGrantsForUser(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });

        await Saga().RemoveAllForUser(UserId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
        _roles.Verify(r => r.DeleteGrant(CommunityId, UserId, It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task SomebodyJoiningTheServerIsSettledInEveryCommunityThatUsesIt()
    {
        _roles.Setup(r => r.GetServersByGuild(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityDiscordServerRecord(CommunityId, Guild, "Arrow Eclipse", Now)
            });
        _mediator.Setup(m => m.Send(
                It.Is<GetUserByExternalLoginQuery>(q =>
                    q.ExternalId == Snowflake.ToString() && q.LoginProviderName == "Discord"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(UserId).Build());

        await Saga().ReconcileGuildMember(Guild, Snowflake, CancellationToken.None);

        VerifyGranted(BronzeRole, Times.Once());
    }

    [Fact]
    [Trait("Verifies", "ROLES-014")]
    public async Task SomebodyJoiningWithNoSiteAccountIsIgnored()
    {
        _roles.Setup(r => r.GetServersByGuild(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityDiscordServerRecord(CommunityId, Guild, "Arrow Eclipse", Now)
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(),
            It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        await Saga().ReconcileGuildMember(Guild, Snowflake, CancellationToken.None);

        VerifyNothingWritten();
    }

    [Fact]
    [Trait("Verifies", "ROLES-010")]
    public async Task AMemberWhoOptedOutEarnsNothing()
    {
        OptedOut();

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyNothingWritten();
        _roles.Verify(r => r.SaveGrant(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<ulong>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-020")]
    public async Task OptingOutTakesEveryManagedRoleOffAndForgetsTheGrant()
    {
        OptedOut();
        Holds("[P.B] BRONZE", "[PHOENIX] SINGLE BOSS BREAKER");
        AlreadyHolds(BronzeRole, BreakerRole);

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyRevoked(BronzeRole, Times.Once());
        VerifyRevoked(BreakerRole, Times.Once());
        _roles.Verify(r => r.DeleteGrant(CommunityId, UserId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "ROLES-020")]
    public async Task WalkingIntoTheServerAfterOptingOutHandsNothingBack()
    {
        OptedOut();
        _roles.Setup(r => r.GetServersByGuild(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordServerRecord(CommunityId, Guild, "Arrow Eclipse", Now) });
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByExternalLoginQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(UserId).Build());

        await Saga().ReconcileGuildMember(Guild, Snowflake, CancellationToken.None);

        VerifyNothingWritten();
    }

    [Fact]
    [Trait("Verifies", "ROLES-023")]
    public async Task TheDryRunListsWhatOptingOutWillTakeOff()
    {
        OptedOut();
        AlreadyHolds(BronzeRole);

        var pending = await Saga().PreviewCommunity(CommunityId, CancellationToken.None);

        var plan = Assert.Single(pending);
        Assert.Equal(UserId, plan.UserId);
        Assert.Equal(new[] { "[P.B] BRONZE" }, plan.Revoking);
        Assert.Empty(plan.Granting);
    }

    [Fact]
    [Trait("Verifies", "ROLES-016")]
    public async Task ARefusedRevokeDoesNotStopTheOthersComingOff()
    {
        InCommunity(null);
        AlreadyHolds(BronzeRole, GoldRole);
        _bot.Setup(b => b.RemoveRole(Guild, Snowflake, BronzeRole, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Missing Permissions"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None));

        VerifyRevoked(GoldRole, Times.Once());
        _roles.Verify(r => r.SaveGrant(CommunityId, UserId, Snowflake, Now, It.IsAny<CancellationToken>()),
            Times.Once);
        _roles.Verify(r => r.DeleteGrant(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "ROLES-019")]
    public async Task RevokingEverythingAttemptsEveryRolePastOneDiscordRefuses()
    {
        AlreadyHolds(BronzeRole, GoldRole, BreakerRole);
        _roles.Setup(r => r.GetGrantsForUser(UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityDiscordGrantRecord(CommunityId, UserId, Snowflake, Now) });
        _bot.Setup(b => b.RemoveRole(Guild, Snowflake, BronzeRole, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Missing Permissions"));

        await Saga().RemoveAllForUser(UserId, CancellationToken.None);

        VerifyRevoked(GoldRole, Times.Once());
        VerifyRevoked(BreakerRole, Times.Once());
        _roles.Verify(r => r.DeleteGrant(CommunityId, UserId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
