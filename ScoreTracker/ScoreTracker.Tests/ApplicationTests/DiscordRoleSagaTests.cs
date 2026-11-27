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

/// <summary>
///     The five facts, one at a time. Every test starts from a member who qualifies on all of them
///     and knocks exactly one down, because the rule is an AND and a bug in it looks like one
///     conjunct quietly not being read.
/// </summary>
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

    // ---- setup helpers ----------------------------------------------------------------------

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

    /// <summary>
    ///     Titles come from ONE read scoped to the community's mapped titles, not a per-member
    ///     read of everything somebody holds — so the stub answers the bulk shape.
    /// </summary>
    private void Holds(params string[] titles)
    {
        _titles.Setup(t => t.GetUsersWithTitles(MixEnum.Phoenix2, It.IsAny<IEnumerable<Name>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(titles.Select(t =>
                new TitleAchievedRecord(UserId, Name.From(t), ParagonLevel.None)));
    }

    /// <summary>
    ///     Both reads, because a one-member reconcile fetches by id and a bulk pass reads the
    ///     server's roster once. A test that set only one would pass on the path it happened to
    ///     take and say nothing about the other.
    /// </summary>
    private void AlreadyHolds(params ulong[] roleIds)
    {
        _bot.Setup(b => b.GetMemberRoles(Guild, Snowflake, It.IsAny<CancellationToken>()))
            .ReturnsAsync(roleIds);
        _bot.Setup(b => b.GetGuildMemberRoles(Guild, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<ulong, IReadOnlyCollection<ulong>> { [Snowflake] = roleIds });
    }

    /// <summary>The fifth fact: the player's own say-so (D22).</summary>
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

    // ---- all four true ----------------------------------------------------------------------

    [Fact]
    [Trait("Verifies", "ROLES-010")]
    public async Task AMemberWhoQualifiesGetsTheRoleAndIsRemembered()
    {
        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(BronzeRole, Times.Once());
        _roles.Verify(r => r.SaveGrant(CommunityId, UserId, Snowflake, Now, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ---- each fact knocked down -------------------------------------------------------------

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

    /// <summary>
    ///     Unlinking Discord leaves no login to read, so the grant row is the only thing that still
    ///     knows which account to take the role off. Without it the role stands forever.
    /// </summary>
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

    // ---- exclusivity ------------------------------------------------------------------------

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

    /// <summary>Only pumbility competes — a boss breaker sits alongside a gem, not instead of it.</summary>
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

    // ---- the silent-failure guards ----------------------------------------------------------

    /// <summary>
    ///     Discord rejects a role above the bot without telling the player, so the write is never
    ///     spent: it would turn a configuration problem the page can show into a silent one.
    /// </summary>
    [Fact]
    [Trait("Verifies", "ROLES-012")]
    public async Task ARoleTheBotCannotAssignIsSkippedRatherThanAttempted()
    {
        _roles.Setup(r => r.GetMappings(CommunityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityTitleRoleRecord("[P.B] BRONZE", AboveBotRole) });

        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        VerifyGranted(AboveBotRole, Times.Never());
    }

    /// <summary>
    ///     The stall. A role that drifts above the bot AFTER it was handed out is still earned —
    ///     taking it back because the bot momentarily cannot re-grant it strips every earner, and
    ///     Discord refuses the removal too, which used to end the pass for everyone behind them.
    /// </summary>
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

    /// <summary>
    ///     One member Discord refuses is one member. The candidate order is stable, so without
    ///     isolation the same people are stranded on every pass, forever, behind whoever failed.
    /// </summary>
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

    /// <summary>
    ///     Pump United (2026-10-18): Discord refused every write in the server, and the pass counted
    ///     only what changed — zero — so Check now said everyone already had the right roles (D27). A
    ///     refusal the whole server shares also says the same thing for every member, so the pass
    ///     stops at the first one instead of asking once per member (D28).
    /// </summary>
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

    /// <summary>
    ///     A refusal about one member — they left between the read and the write — says nothing about
    ///     the next one, so it is counted and the pass carries on.
    /// </summary>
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

    /// <summary>The first member, plus a second who qualifies the same way.</summary>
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

    /// <summary>
    ///     A roster that cannot be read is an outage, not an empty server. Reporting success here
    ///     let an admin watch "take the role off everyone" finish having removed nothing — and the
    ///     mapping was then deleted, leaving exactly the orphan D13 was reversed to prevent.
    /// </summary>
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

    /// <summary>
    ///     A grant row means "holds at least one role we handed out", which is what the page counts
    ///     when it says how many members have one. Keying it on "member with Discord linked"
    ///     instead gave a row to everyone who had never been in the server.
    /// </summary>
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

    /// <summary>
    ///     A sweep used to spend a DbContext and a round trip per member whether or not anything
    ///     moved. Most members of most communities hold nothing here.
    /// </summary>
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

    /// <summary>A mapping naming a title the game retired stops handing out its role, quietly.</summary>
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

    /// <summary>
    ///     A guild the bot was removed from — or cannot see mid-reconnect — reports no roles. Nothing
    ///     can be decided without it, so a pass stops with the outage. Reading on used to make every
    ///     member "not in the server": it stripped nobody, but it deleted every grant row, the only
    ///     record of whom to take roles back from once somebody leaves or unlinks (D30).
    /// </summary>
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

    /// <summary>A mapping pointing at a deleted role must not be asked for — it no longer exists.</summary>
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

    // ---- bulk paths -------------------------------------------------------------------------

    /// <summary>
    ///     A sweep over the roster alone never visits somebody who left, so their roles would stand
    ///     forever. The grants are the other half of the work list.
    /// </summary>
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

    /// <summary>
    ///     The cost regression. Reading a member's titles one at a time pulled every row they hold
    ///     — all 272 titles' worth, each with a ParagonLevel to parse — once per member, and
    ///     fetching each member from Discord separately cost an HTTP round trip each. A sweep over
    ///     a real community took twenty seconds. Both are one read now, and this fails if either
    ///     goes back to being per-member.
    /// </summary>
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

    /// <summary>
    ///     Settling ONE person still goes by id — that read needs no privileged intent, and
    ///     downloading a whole server to answer a single title change would be worse than the
    ///     problem it solves.
    /// </summary>
    [Fact]
    public async Task SettlingOneMemberDoesNotDownloadTheWholeServer()
    {
        await Saga().ReconcileOne(CommunityId, UserId, CancellationToken.None);

        _bot.Verify(b => b.GetMemberRoles(Guild, Snowflake, It.IsAny<CancellationToken>()), Times.Once);
        _bot.Verify(b => b.GetGuildMemberRoles(It.IsAny<ulong>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    ///     The bar is deterministic because the work list is known before the first write. A
    ///     progress report that only ever grew its own denominator would be a spinner with numbers
    ///     on it.
    /// </summary>
    [Fact]
    [Trait("Verifies", "ROLES-018")]
    public async Task ASweepReportsItsWholeWorkListBeforeItStarts()
    {
        InCommunity(CommunityRole.Member);
        var reports = new List<DiscordRoleProgress>();

        await Saga().ReconcileCommunity(CommunityId, CancellationToken.None,
            new Progress<DiscordRoleProgress>(reports.Add));

        // Progress<T> posts to the sync context, so drain it before asserting.
        await Task.Delay(50);
        Assert.NotEmpty(reports);
        Assert.Equal(0, reports[0].Done);
        Assert.All(reports, r => Assert.Equal(reports[0].Total, r.Total));
        Assert.Equal(reports[0].Total, reports[^1].Done);
    }

    /// <summary>
    ///     Taking one role back reads the roster once rather than fetching each grant holder, and
    ///     counts only the people who actually hold it — a bar whose denominator is "everyone we
    ///     ever granted for" finishes instantly and tells you nothing.
    /// </summary>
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

    /// <summary>
    ///     A member with no Discord linked and no grant row cannot be changed by a pass, so they
    ///     are not on its work list. On World — every account on the site — carrying them made the
    ///     progress bar read "12 of 14,000" while it did almost nothing.
    /// </summary>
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

    /// <summary>
    ///     Dropping them from the work list must not drop them from the RULE: somebody who left
    ///     the community is reached through their grant row, not the roster.
    /// </summary>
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

    /// <summary>
    ///     The purge reads the grant row rather than the external login, because Identity deletes
    ///     the login on its first pass and this consumer would be racing it.
    /// </summary>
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

    // ---- the fifth fact: the player's own say-so (D22) --------------------------------------

    /// <summary>
    ///     Opting out is read by the rule, not done by the command: a member who qualifies on
    ///     every other fact earns nothing while the row stands.
    /// </summary>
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

    /// <summary>
    ///     The join event is the angle most likely to hand a role straight back — it fires the
    ///     moment somebody walks in — so it has to go through the same fact as everything else.
    /// </summary>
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

    /// <summary>
    ///     The dry run runs the same planner, so an admin sees the opt-out's revoke coming before
    ///     Check now does it — and never sees it described as anything else.
    /// </summary>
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

    /// <summary>
    ///     A revoke pass attempts every role, not just the ones before the first refusal: somebody
    ///     wearing one role above the bot used to keep the assignable one behind it too. The refusal
    ///     still surfaces, and the grant row stays, because they are still wearing something.
    /// </summary>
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

    /// <summary>
    ///     The sibling of ARefusedRevokeDoesNotStopTheOthersComingOff, on the path where the REASON
    ///     for the roles is going away rather than the member's standing changing. It matters most
    ///     on the purge: RemoveAllForUser deletes the grant row whether or not this succeeded, and
    ///     that row is the last handle on the Discord account once Identity has dropped the
    ///     external login — so a role skipped here is a role nothing can ever take back.
    /// </summary>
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
        // The purge still completes — it must not stall on one community's Discord.
        _roles.Verify(r => r.DeleteGrant(CommunityId, UserId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
