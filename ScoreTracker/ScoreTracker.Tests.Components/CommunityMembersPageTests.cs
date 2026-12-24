using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Communities;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityMembersPageTests : ComponentTestBase
{
    private static readonly Guid CreatorId = Guid.NewGuid();
    private static readonly Guid AdminId = Guid.NewGuid();
    private static readonly Guid MemberId = Guid.NewGuid();
    private static readonly Guid BannedId = Guid.NewGuid();

    private readonly Mock<IMediator> _mediator = new();
    private readonly Community _community;

    public CommunityMembersPageTests()
    {
        _community = new Community(Name.From("Acme"), CreatorId, CommunityPrivacyType.Private,
            new[]
            {
                new CommunityMember(CreatorId, CommunityRole.Creator, CommunityPermission.All, null, null),
                new CommunityMember(AdminId, CommunityRole.Admin, CommunityPermission.ManageInviteLinks, CreatorId,
                    null),
                new CommunityMember(MemberId, CommunityRole.Member, CommunityPermission.None, null, null),
                new CommunityMember(BannedId, CommunityRole.Banned, CommunityPermission.None, null, null)
            },
            Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), false,
            Community.DefaultAdminPermissionsSeed, null);

        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_community);
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityRosterQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Row(CreatorId, "TheCreator", CommunityRole.Creator, CommunityPermission.All),
                Row(AdminId, "TheAdmin", CommunityRole.Admin, CommunityPermission.ManageInviteLinks),
                Row(MemberId, "TheMember", CommunityRole.Member, CommunityPermission.None),
                Row(BannedId, "TheBanned", CommunityRole.Banned, CommunityPermission.None)
            });
        Services.AddSingleton(_mediator.Object);
    }

    private static CommunityMemberRecord Row(Guid id, string name, CommunityRole role,
        CommunityPermission permissions) =>
        new(id, Name.From(name), new Uri("https://piu.test/avatar.png"), role, permissions, IsPublic: true);

    private void GivenMyRole(CommunityRole? role, CommunityPermission permissions)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityRoleQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommunityRoleRecord(role, permissions));
    }

    private IRenderedComponent<CommunityMembers> Render()
    {
        Services.GetRequiredService<Bunit.TestDoubles.FakeNavigationManager>()
            .NavigateTo("/Community/Members?CommunityName=Acme");
        return RenderComponent<CommunityMembers>();
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-004")]
    public void RosterRendersEveryMemberIncludingBans()
    {
        GivenMyRole(CommunityRole.Member, CommunityPermission.None);
        var cut = Render();
        Assert.Contains("TheCreator", cut.Markup);
        Assert.Contains("TheAdmin", cut.Markup);
        Assert.Contains("TheMember", cut.Markup);
        Assert.Contains("TheBanned", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-002")]
    [Trait("Verifies", "MEMBERS-005")]
    public void PlainMemberSeesNoManagementControls()
    {
        GivenMyRole(CommunityRole.Member, CommunityPermission.None);
        var cut = Render();
        Assert.DoesNotContain("Promote to Admin", cut.Markup);
        Assert.DoesNotContain("Ban", cut.FindAll("button").Select(b => b.TextContent.Trim()));
        Assert.DoesNotContain("Delete Community", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-005")]
    public void CreatorSeesFullManagementSurface()
    {
        GivenMyRole(CommunityRole.Creator, CommunityPermission.All);
        var cut = Render();
        Assert.Contains("Promote to Admin", cut.Markup);
        Assert.Contains("Make Creator", cut.Markup);
        Assert.Contains("Default Admin Permissions", cut.Markup);
        Assert.Contains("Delete Community", cut.Markup);
        Assert.Contains("Unban", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-003")]
    [Trait("Verifies", "MEMBERS-005")]
    public void AdminWithManageUsersOnlySeesBanButNotPromoteOrSettings()
    {
        GivenMyRole(CommunityRole.Admin, CommunityPermission.ManageUsers);
        var cut = Render();
        Assert.Contains("Ban", cut.FindAll("button").Select(b => b.TextContent.Trim()));
        Assert.DoesNotContain("Promote to Admin", cut.Markup);
        Assert.DoesNotContain("Default Admin Permissions", cut.Markup);
        Assert.DoesNotContain("Delete Community", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-005")]
    public void AdminWithPromoteSeesPromoteAndEditPermissions()
    {
        GivenMyRole(CommunityRole.Admin, CommunityPermission.PromoteAdmins);
        var cut = Render();
        Assert.Contains("Promote to Admin", cut.Markup);
        Assert.Contains("Edit Permissions", cut.Markup);
        Assert.DoesNotContain("Make Creator", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-003")]
    public void EveryDelegablePermissionIsOfferedToTheCreator()
    {
        GivenMyRole(CommunityRole.Creator, CommunityPermission.All);
        var cut = Render();

        foreach (var permission in Enum.GetValues<CommunityPermission>()
                     .Where(p => p is not (CommunityPermission.None or CommunityPermission.All)))
            Assert.Contains(PermissionLabels[permission], cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-011")]
    public async Task TickingManageDiscordSendsTheFlagToTheCommand()
    {
        GivenMyRole(CommunityRole.Creator, CommunityPermission.All);
        var cut = Render();

        await cut.FindAll("input[type=checkbox]")
            .Single(input => Label(input)?.Contains("Manage Discord roles") == true)
            .ChangeAsync(new ChangeEventArgs { Value = true });

        _mediator.Verify(m => m.Send(
            It.Is<IRequest>(c => c is SetDefaultAdminPermissionsCommand &&
                                 ((SetDefaultAdminPermissionsCommand)c).Permissions
                                 .HasFlag(CommunityPermission.ManageDiscord)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private Guid GivenAnInviteLink(DateOnly? expires = null)
    {
        var code = Guid.NewGuid();
        _community.InviteCodes[code] = expires;
        return code;
    }

    private static IRefreshableElementCollection<IElement> RevokeButtons(IRenderedComponent<CommunityMembers> cut) =>
        cut.FindAll("button[aria-label='Revoke invite link']");

    private void VerifyRevoked(Guid code) =>
        _mediator.Verify(m => m.Send(new RevokeInviteLinkCommand(Name.From("Acme"), code),
            It.IsAny<CancellationToken>()), Times.Once);

    [Fact]
    [Trait("Verifies", "MEMBERS-014")]
    [Trait("Verifies", "MEMBERS-017")]
    [Trait("Verifies", "MEMBERS-018")]
    public async Task ARevokedLinkLeavesTheListAtOnce()
    {
        var neverExpires = GivenAnInviteLink();
        var expiresFirst = GivenAnInviteLink(new DateOnly(2026, 12, 31));
        GivenMyRole(CommunityRole.Admin, CommunityPermission.ManageInviteLinks);
        var cut = Render();

        await RevokeButtons(cut)[0].ClickAsync(new MouseEventArgs());

        VerifyRevoked(expiresFirst);
        Assert.DoesNotContain($"{expiresFirst.ToString()[..8]}…", cut.Markup);
        Assert.Contains($"{neverExpires.ToString()[..8]}…", cut.Markup);

        await Assert.Single(RevokeButtons(cut)).ClickAsync(new MouseEventArgs());

        VerifyRevoked(neverExpires);
        Assert.Contains("No invite links yet — create one to bring people in.", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task ARefusedRevokeSaysSoAndKeepsTheLink()
    {
        var code = GivenAnInviteLink();
        GivenMyRole(CommunityRole.Creator, CommunityPermission.All);
        _mediator.Setup(m => m.Send(It.IsAny<RevokeInviteLinkCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DeniedFromCommunityException("no longer an admin"));
        var cut = Render();

        await Assert.Single(RevokeButtons(cut)).ClickAsync(new MouseEventArgs());

        Assert.Equal("Could not revoke the invite link.",
            Assert.Single(Services.GetRequiredService<ISnackbar>().ShownSnackbars).Message);
        Assert.Contains($"{code.ToString()[..8]}…", cut.Markup);
        Assert.False(Assert.Single(RevokeButtons(cut)).HasAttribute("disabled"));
    }

    [Theory]
    [InlineData(CommunityRole.Member, CommunityPermission.None)]
    [InlineData(CommunityRole.Admin, CommunityPermission.All & ~CommunityPermission.ManageInviteLinks)]
    [Trait("Verifies", "MEMBERS-014")]
    [Trait("Verifies", "MEMBERS-018")]
    public void NobodyWithoutTheInvitePermissionSeesALinkOrItsRevokeButton(CommunityRole role,
        CommunityPermission permissions)
    {
        var code = GivenAnInviteLink();
        GivenMyRole(role, permissions);

        var cut = Render();

        Assert.Contains("TheMember", cut.Markup);
        Assert.Empty(RevokeButtons(cut));
        Assert.DoesNotContain(code.ToString()[..8], cut.Markup);
    }

    private static string? Label(IElement input) => input.Closest("label")?.TextContent;

    private static readonly Dictionary<CommunityPermission, string> PermissionLabels = new()
    {
        [CommunityPermission.ManageInviteLinks] = "Manage invite links",
        [CommunityPermission.PromoteAdmins] = "Promote other admins",
        [CommunityPermission.ManageUsers] = "Manage users (ban/unban)",
        [CommunityPermission.ManageChannelSubscriptions] = "Manage channel subscriptions",
        [CommunityPermission.ModerateComments] = "Moderate comments (remove/mute)",
        [CommunityPermission.ManageDiscord] = "Manage Discord roles"
    };
}
