using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.Communities.Application;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Events;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class CommunityManagementSagaTests
{
    private readonly Mock<IBus> _bus = new();
    private readonly Mock<ICommunityRepository> _communities = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IDiscordRoleService> _discordRoles = new();
    private readonly Mock<IDiscordRoleRepository> _roleConfiguration = new();

    private CommunityManagementSaga Build(Guid actingUserId)
    {
        _currentUser.SetupGet(u => u.User).Returns(new UserBuilder().WithId(actingUserId).Build());
        _currentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        return new CommunityManagementSaga(_communities.Object, _currentUser.Object, _mediator.Object,
            _bus.Object, _discordRoles.Object, _roleConfiguration.Object);
    }

    private void GivenCommunity(Community community)
    {
        _communities.Setup(c => c.GetCommunityByName(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);
    }

    private static Community Community(Guid creator, params Guid[] members)
    {
        var ids = new List<Guid> { creator };
        ids.AddRange(members);
        return new Community(Name.From("Acme"), creator, CommunityPrivacyType.Public, ids,
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-006")]
    public async Task PromoteMemberSavesTheTargetAsAdmin()
    {
        var creator = Guid.NewGuid();
        var member = Guid.NewGuid();
        var community = Community(creator, member);
        GivenCommunity(community);

        await Build(creator).Handle(
            new PromoteMemberCommand(Name.From("Acme"), member, CommunityPermission.ManageInviteLinks),
            CancellationToken.None);

        _communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => comm.RoleOf(member) == CommunityRole.Admin),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-006")]
    public async Task PromoteByAPlainMemberIsRejectedByTheAggregate()
    {
        var creator = Guid.NewGuid();
        var member = Guid.NewGuid();
        var other = Guid.NewGuid();
        GivenCommunity(Community(creator, member, other));

        await Assert.ThrowsAsync<CommunityPermissionException>(() =>
            Build(member).Handle(
                new PromoteMemberCommand(Name.From("Acme"), other, CommunityPermission.ManageInviteLinks),
                CancellationToken.None));
        _communities.Verify(c => c.SaveCommunity(It.IsAny<Community>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-009")]
    public async Task BanMemberSavesTheTargetBanned()
    {
        var creator = Guid.NewGuid();
        var member = Guid.NewGuid();
        GivenCommunity(Community(creator, member));

        await Build(creator).Handle(new BanMemberCommand(Name.From("Acme"), member), CancellationToken.None);

        _communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => comm.IsBanned(member) && !comm.MemberIds.Contains(member)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-010")]
    public async Task TransferOwnershipSavesTheNewCreator()
    {
        var creator = Guid.NewGuid();
        var member = Guid.NewGuid();
        GivenCommunity(Community(creator, member));

        await Build(creator).Handle(new TransferCommunityOwnershipCommand(Name.From("Acme"), member),
            CancellationToken.None);

        _communities.Verify(c => c.SaveCommunity(
            It.Is<Community>(comm => comm.OwnerId == member && comm.RoleOf(creator) == CommunityRole.Admin),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-015")]
    public async Task DeleteCommunityByTheCreatorDeletesAndAnnouncesTheFact()
    {
        var creator = Guid.NewGuid();
        var communityId = Guid.NewGuid();
        GivenCommunity(Community(creator));
        _communities.Setup(c => c.DeleteCommunity(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(communityId);

        await Build(creator).Handle(new DeleteCommunityCommand(Name.From("Acme")), CancellationToken.None);

        _communities.Verify(c => c.DeleteCommunity(It.Is<Name>(n => (string)n == "Acme"),
            It.IsAny<CancellationToken>()), Times.Once);
        // The event is how other verticals settle what THEY hold against the club — ChartComments
        // archives its comments off this fact. Id and name both ride, because this is the last
        // moment the pair exists.
        _bus.Verify(b => b.Publish(It.Is<CommunityDeletedEvent>(e =>
                e.CommunityId == communityId && (string)e.CommunityName == "Acme"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-015")]
    public async Task DeletingNothingAnnouncesNothing()
    {
        // The repository returns null when no row matched — a race with another delete. A fact
        // that did not happen is not published.
        var creator = Guid.NewGuid();
        GivenCommunity(Community(creator));
        _communities.Setup(c => c.DeleteCommunity(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        await Build(creator).Handle(new DeleteCommunityCommand(Name.From("Acme")), CancellationToken.None);

        _bus.Verify(b => b.Publish(It.IsAny<CommunityDeletedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-015")]
    public async Task DeleteCommunityByANonCreatorThrows()
    {
        var creator = Guid.NewGuid();
        var member = Guid.NewGuid();
        GivenCommunity(Community(creator, member));

        await Assert.ThrowsAsync<CommunityPermissionException>(() =>
            Build(member).Handle(new DeleteCommunityCommand(Name.From("Acme")), CancellationToken.None));
        _communities.Verify(c => c.DeleteCommunity(It.IsAny<Name>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _bus.Verify(b => b.Publish(It.IsAny<CommunityDeletedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RosterHidesPrivateProfilesFromViewersOutsideTheCommunity()
    {
        var member = Guid.NewGuid();
        var outsideViewer = Guid.NewGuid();
        _communities.Setup(c => c.GetRoster(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityMemberRecord(member, Name.From("Hidden"), new Uri("https://piu.test/a.png"),
                    CommunityRole.Member, CommunityPermission.None, IsPublic: false)
            });

        var outside = await Build(outsideViewer).Handle(new GetCommunityRosterQuery(Name.From("Acme")),
            CancellationToken.None);
        Assert.Empty(outside);

        var inside = await Build(member).Handle(new GetCommunityRosterQuery(Name.From("Acme")),
            CancellationToken.None);
        Assert.Single(inside);
    }

    [Fact]
    public async Task GetMyCommunityRoleReturnsTheCallersStanding()
    {
        var creator = Guid.NewGuid();
        GivenCommunity(Community(creator));

        var role = await Build(creator).Handle(new GetMyCommunityRoleQuery(Name.From("Acme")),
            CancellationToken.None);

        Assert.Equal(CommunityRole.Creator, role.Role);
        Assert.Equal(CommunityPermission.All, role.Permissions);
    }

    [Fact]
    public async Task GetMyCommunityRoleReturnsNullRoleForANonMember()
    {
        var creator = Guid.NewGuid();
        GivenCommunity(Community(creator));

        var role = await Build(Guid.NewGuid()).Handle(new GetMyCommunityRoleQuery(Name.From("Acme")),
            CancellationToken.None);

        Assert.Null(role.Role);
    }

    [Fact]
    public async Task GetCommunityMemberRolesPassesTheIdThrough()
    {
        var communityId = Guid.NewGuid();
        var member = Guid.NewGuid();
        _communities.Setup(c => c.GetMemberRoles(communityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityMemberRoleRecord(member, CommunityRole.Admin) });

        var roles = await Build(Guid.NewGuid()).Handle(new GetCommunityMemberRolesQuery(communityId),
            CancellationToken.None);

        var role = Assert.Single(roles);
        Assert.Equal(member, role.UserId);
        Assert.Equal(CommunityRole.Admin, role.Role);
    }

    [Fact]
    public async Task GetCommunityNamesPassesTheIdsThrough()
    {
        var communityId = Guid.NewGuid();
        _communities.Setup(c => c.GetCommunityNames(
                It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(communityId)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, Name> { [communityId] = Name.From("Acme") });

        var names = await Build(Guid.NewGuid()).Handle(new GetCommunityNamesQuery(new[] { communityId }),
            CancellationToken.None);

        Assert.Equal(Name.From("Acme"), names[communityId]);
    }

    /// <summary>
    ///     World and the country communities are the site's. Nothing used to guard this because
    ///     they had no owner and so had no Creator — but naming somebody on the row is now a
    ///     legitimate thing to do (it is how the official Discord gets its title roles), which put
    ///     a delete button on a community holding every account on the site.
    /// </summary>
    [Theory]
    [InlineData("World", false)]
    [InlineData("Japan", true)]
    [Trait("Verifies", "CMTY-014")]
    [Trait("Verifies", "MEMBERS-015")]
    public async Task ASystemCommunityCannotBeDeletedEvenByItsOwner(string name, bool isRegional)
    {
        var creator = Guid.NewGuid();
        GivenCommunity(new Community(Name.From(name), creator, CommunityPrivacyType.Public,
            new[] { new CommunityMember(creator, CommunityRole.Creator, CommunityPermission.All, null, null) },
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), isRegional,
            CommunityPermission.None, null));

        await Assert.ThrowsAsync<CommunityPermissionException>(() =>
            Build(creator).Handle(new DeleteCommunityCommand(Name.From(name)), CancellationToken.None));

        _communities.Verify(c => c.DeleteCommunity(It.IsAny<Name>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
