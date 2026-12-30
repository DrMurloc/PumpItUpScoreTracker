using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Commands;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.CommunityMap;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityMembersTabTests : CommunityPageTestBase
{
    private const string Creates = "Promote to Admin, Make Creator, Mute, Ban";
    private const string CreatesOverAnAdmin = "Edit Permissions, Demote, Make Creator, Mute, Ban";

    private Guid _creator;
    private Guid _admin;
    private Guid _member;
    private Guid _banned;

    private static IReadOnlyList<IElement> Roster(IRenderedFragment page) => page.FindAll("[data-cm-member]");

    private static string NameIn(IElement row) => row.QuerySelector(".piu-player > .name")!.TextContent;

    private static string[] Names(IRenderedFragment page) => Roster(page).Select(NameIn).ToArray();

    private static IElement RowWith(IRenderedFragment page, string player) => Roster(page).Single(row => NameIn(row) == player);

    private static string About(IElement row) => string.Join(" | ", row.QuerySelectorAll(".piu-tag, small").Select(Words));

    private static string Acts(IElement? row) => string.Join(", ", row?.QuerySelectorAll("[data-cm-act]").Select(Words) ?? []);

    private static string[] Folds(IRenderedFragment page) => page.FindAll(".cm-tooling > details > summary .words > span").Select(Words).ToArray();

    private static async Task DoAsync(IRenderedFragment page, string player, string act) => await RowWith(page, player).QuerySelectorAll("[data-cm-act]").Single(item => Words(item) == act).ClickAsync(new MouseEventArgs());

    private static async Task PressInAsync(IRenderedFragment page, string within, string button) => await page.Find(within).QuerySelectorAll("button").Single(each => Words(each) == button).ClickAsync(new MouseEventArgs());

    private static async Task ConfirmAsync(IElement question) => await question.QuerySelector("[data-yes]")!.ClickAsync(new MouseEventArgs());

    private static string? WishOf(IRenderedFragment page, string dialog) => page.Find($"[data-cm-dialog={dialog}]").GetAttribute("data-wish")?.Split(' ')[0];

    private void Verify<T>(T command, Times? times = null) where T : IRequest => Mediator.Verify(m => m.Send(command, It.IsAny<CancellationToken>()), times ?? Times.Once());

    private void Refuse<T>() where T : IRequest => Mediator.Setup(m => m.Send(It.IsAny<T>(), It.IsAny<CancellationToken>())).ThrowsAsync(new CommunityPermissionException("secret"));

    private void Mixed(CommunityPrivacyType privacy = CommunityPrivacyType.PublicWithCode)
    {
        (_creator, _admin, _member, _banned) = (Player("PlayerThree", 14_000), Player("PlayerFour", 13_000), Player("PlayerSix", 12_000), Player("PlayerSeven", 11_000));
        Community(Crew, privacy, _creator, [_banned], _creator, _admin, _member);
        Join(Crew, _admin, CommunityRole.Admin, Now.AddDays(-400), CommunityPermission.ManageInviteLinks | CommunityPermission.ManageUsers);
    }

    [Theory]
    [InlineData(false, "Only members see who plays here.")]
    [InlineData(true, "Nobody by that name.")]
    [Trait("Verifies", "MEMBERS-004")]
    public void WhereOnlyPrivatePlayersLiveTheRosterSaysWhoSeesThem(bool hasAGuest, string says)
    {
        var hidden = Player("PlayerHidden", 17_000, isPublic: false, country: "Greece");
        Community("Greece", members: hasAGuest ? [hidden, Player("PlayerOne", 15_000, country: "Peru")] : [hidden]);

        var page = OpenMembers("Greece");

        Assert.Equal(says, Words(page.Find("[data-cm-nobody]")));
        Assert.Equal(hasAGuest, page.Find("[data-cm-nobody]").HasAttribute("hidden"));
    }

    private Guid ReadAs(string reader)
    {
        if (reader == "visitor") return default;
        var me = reader switch
        {
            "creator" => _creator,
            "banned" => _banned,
            "the site's admin" => Player("PlayerNine", withId: Owner.Id),
            _ => Player("PlayerEight")
        };
        SignIn(me);
        if (reader is "member") Join(Crew, me, at: Now.AddDays(-400));
        if (reader.StartsWith("admin")) Join(Crew, me, CommunityRole.Admin, Now.AddDays(-400), Enum.Parse<CommunityPermission>(reader["admin with ".Length..]));
        return me;
    }

    [Theory]
    [InlineData("creator", Creates, CreatesOverAnAdmin, "Unban", "", "Reported comments, Invite Links, Discord, Community Settings, Default Admin Permissions, Delete Community", false)]
    [InlineData("admin with None", "", "", "", "", "", true)]
    [InlineData("admin with ManageInviteLinks", "", "", "", "", "Invite Links", true)]
    [InlineData("admin with PromoteAdmins", "Promote to Admin", "Edit Permissions, Demote", "", "Edit Permissions, Demote", "", true)]
    [InlineData("admin with ManageUsers", "Ban", "Ban", "Unban", "", "", true)]
    [InlineData("admin with ManageChannelSubscriptions", "", "", "", "", "", true)]
    [InlineData("admin with ModerateComments", "Mute", "", "", "", "Reported comments", true)]
    [InlineData("admin with ManageDiscord", "", "", "", "", "Discord", true)]
    [InlineData("admin with All", "Promote to Admin, Mute, Ban", "Edit Permissions, Demote, Ban", "Unban", "Edit Permissions, Demote", "Reported comments, Invite Links, Discord", true)]
    [InlineData("member", "", "", "", "", "", true)]
    [InlineData("stranger", "", "", "", "", "", false)]
    [InlineData("banned", "", "", "", "", "", false)]
    [InlineData("visitor", "", "", "", "", "", false)]
    [InlineData("the site's admin", "", "", "", "", "", false)]
    [Trait("Verifies", "MEMBERS-002")]
    [Trait("Verifies", "MEMBERS-003")]
    [Trait("Verifies", "MEMBERS-005")]
    [Trait("Verifies", "MEMBERS-016")]
    public void WhoMayDoWhat(string reader, string onAMember, string onAnAdmin, string onABanned, string onThemselves, string tools, bool leaves)
    {
        Mixed();
        var me = ReadAs(reader);
        Links[Guid.NewGuid()] = null;
        Reports.Add(new ReportedCommentRecord(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), IdOf(Crew), null, _member, "PlayerSix", "PlayerFour", CommentReportReason.OffTopic, Now));

        var page = OpenMembers();

        page.HasWhatItsScriptLooksFor("[data-cm-part=members] [data-cm-find] input", "[data-cm-part=members] [data-cm-roster] > [data-cm-nobody]", "[data-cm-part=members] [data-cm-more] .label");
        Assert.Equal(onAMember, Acts(RowWith(page, "PlayerSix")));
        Assert.Equal(onAnAdmin, Acts(RowWith(page, "PlayerFour")));
        Assert.Equal(onABanned, Acts(Roster(page).SingleOrDefault(row => NameIn(row) == "PlayerSeven")));
        Assert.Equal(onThemselves, Acts(Roster(page).SingleOrDefault(row => me != default && row.QuerySelector("a.piu-player")!.GetAttribute("href") == $"/Player/{me}")));
        if (reader != "creator") Assert.Equal("", Acts(RowWith(page, "PlayerThree")));
        Assert.Equal(tools, string.Join(", ", Folds(page)));
        Assert.Equal(leaves, page.FindAll(".cm-bye").Count == 1);
        Assert.Equal(reader == "creator", page.FindAll(".cm-hint").Any(hint => Words(hint).StartsWith("You are the Creator.")));
        Assert.Equal(reader != "creator" && !reader.StartsWith("admin"), page.FindAll(".cm-hint").Any(hint => Words(hint).StartsWith("The roster is visible to everyone;")));
    }

    [Theory]
    [InlineData("creator", "")]
    [InlineData("admin with None", "")]
    [InlineData("admin with ManageInviteLinks", "")]
    [InlineData("admin with PromoteAdmins", "")]
    [InlineData("admin with ManageUsers", "PlayerEight: Ban")]
    [InlineData("admin with ManageChannelSubscriptions", "")]
    [InlineData("admin with ModerateComments", "")]
    [InlineData("admin with ManageDiscord", "")]
    [InlineData("admin with All", "PlayerEight: Ban")]
    [InlineData("member", "")]
    [InlineData("stranger", "")]
    [InlineData("banned", "")]
    [InlineData("visitor", "")]
    [InlineData("the site's admin", "")]
    [Trait("Verifies", "MEMBERS-005")]
    public void NobodyGainsOrLosesAControlOfTodaysPage(string reader, string goes)
    {
        Mixed();
        ReadAs(reader);
        var standing = Standing(Crew);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityRoleQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CommunityRoleRecord(Me == default ? null : standing.RoleOf(Me), standing.PermissionsOf(Me)));
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityRosterQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(standing.Members
            .Select(member => new CommunityMemberRecord(member.UserId, Who(member.UserId).Name, Who(member.UserId).ProfileImage, member.Role, member.Permissions, true)).ToArray());

        var page = OpenMembers();
        var now = Roster(page).SelectMany(row => row.QuerySelectorAll("[data-cm-act]").Select(act => $"{NameIn(row)}: {Words(act)}")).ToArray();
        var parts = Folds(page);
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Dark);
        page = OpenMembers();
        var today = page.FindAll("tbody > tr").SelectMany(row => row.QuerySelectorAll("button").Select(button => $"{Words(row.QuerySelector("span"))}: {Words(button)}")).ToArray();
        var heads = page.FindAll("h5").Select(Words).ToHashSet();
        if (page.FindAll("button").Any(button => Words(button) == "Delete Community")) heads.Add("Delete Community");

        Assert.Equal(goes, string.Join(", ", today.Except(now)));
        Assert.Empty(now.Except(today));
        Assert.Equal(heads.Order(), parts.Order());
    }

    [Theory]
    [InlineData("visitor", false)]
    [InlineData("stranger", false)]
    [InlineData("banned", false)]
    [InlineData("the site's admin", false)]
    [InlineData("member", true)]
    [InlineData("admin with None", true)]
    [InlineData("creator", true)]
    [Trait("Verifies", "MEMBERS-004")]
    [Trait("Verifies", "CMTY-006")]
    public void TheTabListsWhoeverTheRankingRanksForThatReaderAndNobodyElse(string reader, bool seesPrivate)
    {
        Mixed();
        var (hidden, hiddenAndBanned) = (Player("PlayerHidden", 15_000, isPublic: false), Player("PlayerGone", 16_000, isPublic: false));
        Join(Crew, hidden, at: Now.AddDays(-400));
        Join(Crew, hiddenAndBanned, CommunityRole.Banned);
        ReadAs(reader);

        var page = OpenMembers();
        var listed = Roster(page).Where(row => row.QuerySelector(".piu-tag[data-tone]") == null).Select(NameIn).Where(name => name != "PlayerEight").ToArray();

        Assert.Equal(Ranked(page).Order(), listed.Order());
        Assert.Equal(seesPrivate, page.Markup.Contains("PlayerHidden"));
        Assert.Equal(seesPrivate, page.Markup.Contains(hidden.ToString()));
        foreach (var secret in new[] { "PlayerSeven", "PlayerGone" }) Assert.Equal(reader == "creator", page.Markup.Contains(secret));
        Mediator.Verify(m => m.Send(It.IsAny<GetCommunityRosterQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-002")]
    [Trait("Verifies", "MEMBERS-004")]
    public void BannedPlayersComeFirstThenTheCreatorTheAdminsAndTheMembersByName()
    {
        Mixed();
        Join(Crew, Player("playerFive", 10_000), CommunityRole.Admin, Now.AddDays(-400), CommunityPermission.ManageDiscord | CommunityPermission.ManageInviteLinks);
        Join(Crew, Player("PlayerTen"), at: Now.AddDays(-3));
        Join(Crew, Player("PlayerTwo"), at: Now.AddHours(-3));
        Join(Crew, Player("PlayerOne"), at: Now.AddDays(-1));
        Session(_member, Now.AddHours(-5));
        SignIn(_creator);

        var page = OpenMembers();

        Assert.Equal(["PlayerSeven", "PlayerThree", "playerFive", "PlayerFour", "PlayerOne", "PlayerSix", "PlayerTen", "PlayerTwo"], Names(page));
        Assert.Equal(["Banned", "Creator | all permissions", "Communities: Admin | Manage invite links · Manage Discord roles", "Communities: Admin | Manage invite links · Manage users (ban/unban)",
            "Joined 1 day ago", "", "Joined 3 days ago", "Joined Communities: today"], Roster(page).Select(About));
        Assert.Equal("Communities: 5h", Words(RowWith(page, "PlayerSix").QuerySelector(".when")));
        Assert.Equal("2", RowWith(page, "PlayerSix").GetAttribute("data-light"));
        Assert.Equal($"/Player/{_member}", RowWith(page, "PlayerSix").QuerySelector("a.piu-player")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-004")]
    [Trait("Verifies", "MEMBERS-015")]
    public void APlaceHasItsGuestsLastAndMarkedAndItsCreatorKeepsWhatTheyHaveButDeleting()
    {
        var (me, local, guest) = (Player("PlayerOne", country: "Peru"), Player("PlayerTwo", country: "Peru"), Player("PlayerEleven", country: "Chile"));
        Community("Peru", owner: me, members: [me, local, guest]);

        Assert.Equal(["PlayerOne: Creator | all permissions", "PlayerTwo: ", "PlayerEleven: Guest"], Roster(OpenMembers("Peru")).Select(row => $"{NameIn(row)}: {About(row)}"));
        Assert.Empty(OpenMembers("Peru").FindAll(".cm-hint, .cm-tooling > *, [data-cm-act], .cm-bye"));

        SignIn(me);
        var page = OpenMembers("Peru");
        Assert.Equal(Creates, Acts(RowWith(page, "PlayerEleven")));
        Assert.Equal(["Discord", "Community Settings", "Default Admin Permissions"], Folds(page));
        Assert.Empty(page.FindAll("[data-cm-dialog=delete], .cm-bye"));
    }

    [Theory]
    [InlineData("Chile", true)]
    [InlineData("Peru", false)]
    [Trait("Verifies", "MEMBERS-005")]
    public void AGuestOfAPlaceMayOnlyLeaveItAndWhoeverLivesThereMayNot(string home, bool leaves)
    {
        var (me, local) = (Player("PlayerOne", country: home), Player("PlayerTwo", country: "Peru"));
        Community("Peru", members: [me, local]);
        SignIn(me);

        var page = OpenMembers("Peru");

        Assert.Equal(leaves, page.FindAll(".cm-bye").Count == 1);
        Assert.Empty(page.FindAll("[data-cm-act], .cm-tooling > *, .cm-hint"));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-005")]
    public void ACreatorWhoIsAGuestOfTheirOwnPlaceMayNotLeaveIt()
    {
        var (me, local) = (Player("PlayerOne", country: "Chile"), Player("PlayerTwo", country: "Peru"));
        Community("Peru", owner: me, members: [me, local]);
        SignIn(me);

        var page = OpenMembers("Peru");

        Assert.Equal(["PlayerTwo", "PlayerOne"], Names(page));
        Assert.Empty(page.FindAll(".cm-bye"));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-002")]
    public void ACreatorWhoIsNoMemberStillRunsTheirCommunityAndSeesWhatAnyoneElseDoes()
    {
        var (me, local, hidden, gone) = (Player("PlayerOne", country: "Chile"), Player("PlayerTwo", country: "Peru"), Player("PlayerHidden", isPublic: false, country: "Peru"), Player("PlayerGone", isPublic: false, country: "Peru"));
        Community("Peru", owner: me, banned: [gone], members: [local, hidden]);
        SignIn(me);

        var page = OpenMembers("Peru");

        Assert.Equal(["PlayerTwo"], Names(page));
        Assert.Equal("Promote to Admin, Make Creator, Ban", Acts(RowWith(page, "PlayerTwo")));
        Assert.Contains("Manage", page.FindAll(".piu-pagehead .piu-btn").Select(Words));
        Assert.DoesNotContain("PlayerHidden", page.Markup);
        Assert.DoesNotContain("PlayerGone", page.Markup);
    }

    [Theory]
    [InlineData("CommunityName=Example%20Crew")]
    [InlineData("communityName=example+crew")]
    [InlineData("CommunityName=Example%2520Crew")]
    [InlineData("CommunityName=Example%20Crew&Board=Singles&Page=1")]
    [Trait("Verifies", "MEMBERS-001")]
    public void AnyOldAddressOpensThePageOnMembers(string query)
    {
        Community(Crew, members: Player("PlayerOne", 16_000, singles: 9));

        var page = OpenMembersAt($"/Community/Members?{query}");

        Assert.Equal(Crew, page.Find("h1").TextContent);
        Assert.Equal("members", page.Find(".cm-body").GetAttribute("data-on"));
        Assert.Equal("Members", Words(page.Find(".piu-tabs > a[aria-current]")));
        Assert.Equal(["PlayerOne"], Names(page));
        Assert.Equal("Find a member", page.Find("[data-cm-find] input").GetAttribute("aria-label"));
        Assert.Equal(query.Contains("Singles") ? "Singles" : "Combined", page.Find("[data-cm-board]").GetAttribute("data-cm-board"));
    }

    [Theory]
    [InlineData("CommunityName=Nobody%20Here")]
    [InlineData("CommunityName=")]
    [InlineData("")]
    [InlineData("CommunityName=Private%20Crew")]
    [Trait("Verifies", "MEMBERS-001")]
    [Trait("Verifies", "CMTY-006")]
    public void WhatIsNotThereAndWhatMayNotBeReadSayTheSame(string query)
    {
        SignIn(Player("PlayerSix"));
        Community("Private Crew", CommunityPrivacyType.Private, members: Player("PlayerOne", 16_000));

        var page = OpenMembersAt($"/Community/Members?{query}");

        Assert.Equal("Community was not found.", page.Find(".piu-gate h1").TextContent);
        Assert.DoesNotContain("PlayerOne", page.Markup);
    }

    [Theory]
    [InlineData(FeatureState.Dark, Crew)]
    [InlineData(FeatureState.SemiDark, Crew)]
    [InlineData(FeatureState.Live, "World")]
    public void WhileTheMapIsHiddenAndForWorldItIsTodaysPage(FeatureState state, string community)
    {
        Toggles.Set(FeatureToggle.CommunityMap, state);
        SignIn(Player("PlayerOne"));
        Community(community, members: Me);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityRoleQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CommunityRoleRecord(CommunityRole.Member, CommunityPermission.None));
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityRosterQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<CommunityMemberRecord>());

        var page = OpenMembers(community);

        Assert.Empty(page.FindAll(".cm-page"));
        Assert.Equal($"{community} — Members", page.Find("h4").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<GetActivityEverywhereQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TheRosterIsDrawnOnceSomebodyOpensIt()
    {
        Community(Crew, members: Player("PlayerOne", 16_000));

        var page = Open();
        Assert.Single(page.FindAll("[data-waits-for-the-members]"));
        Assert.Empty(page.FindAll("[data-cm-roster]"));

        await page.InvokeAsync(() => page.FindComponent<CommunityPage>().Instance.OpenMembers());
        Assert.Equal(["PlayerOne"], Names(page));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-005")]
    public async Task OfALongRosterOnlyTheRowsInSightCarryTheirMenus()
    {
        var players = Enumerable.Range(1, 60).Select(i => Player($"Player{i:00}")).ToArray();
        Community(Crew, owner: players[0], members: players);
        SignIn(players[0]);

        var page = OpenMembers();
        Assert.Equal((60, 39, 20), (Names(page).Length, page.FindAll(".cm-roster .piu-menu").Count, page.FindAll("[data-cm-bare]").Count));

        await page.InvokeAsync(() => page.FindComponent<CommunityPage>().Instance.ComeNear([players[59]]));
        Assert.Equal(Creates, Acts(RowWith(page, "Player60")));
        Assert.Equal(19, page.FindAll("[data-cm-bare]").Count);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-006")]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task APromotionGrantsTheDefaultsAndTheRowSaysSo()
    {
        Mixed();
        Defaults = CommunityPermission.ManageUsers;
        SignIn(_creator);
        Mediator.Setup(m => m.Send(It.IsAny<PromoteMemberCommand>(), It.IsAny<CancellationToken>()))
            .Callback((PromoteMemberCommand does, CancellationToken _) => Join(Crew, does.UserId, CommunityRole.Admin, Now.AddDays(-400), does.Permissions)).Returns(Task.CompletedTask);

        var page = OpenMembers();
        await DoAsync(page, "PlayerSix", "Promote to Admin");

        Verify(new PromoteMemberCommand(Crew, _member, CommunityPermission.ManageUsers));
        Assert.Equal("Communities: Admin | Manage users (ban/unban)", About(RowWith(page, "PlayerSix")));
    }

    [Theory]
    [InlineData("Promote to Admin", "PlayerSix", "Communities: Could not promote this member.")]
    [InlineData("Demote", "PlayerFour", "Communities: Could not demote this admin.")]
    [InlineData("Unban", "PlayerSeven", "Communities: Could not unban this member.")]
    [InlineData("Unmute", "PlayerSix", "Could not lift the mute.")]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task WhatIsRefusedSaysSoAndLeavesTheRowAsItWas(string act, string player, string words)
    {
        Mixed();
        Muted.Add(_member);
        SignIn(_creator);
        Refuse<PromoteMemberCommand>();
        Refuse<DemoteMemberCommand>();
        Refuse<UnbanMemberCommand>();
        Refuse<LiftCommentRestrictionCommand>();
        var page = OpenMembers();
        var before = About(RowWith(page, player));

        await DoAsync(page, player, act);

        Assert.Contains(words, Said());
        Assert.DoesNotContain("secret", Said());
        Assert.Equal(before, About(RowWith(page, player)));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-009")]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task ABanAsksInTheRowFirstAndTakesThePlayerOffTheRanking()
    {
        Mixed();
        SignIn(_creator);
        Mediator.Setup(m => m.Send(It.IsAny<BanMemberCommand>(), It.IsAny<CancellationToken>())).Callback((BanMemberCommand does, CancellationToken _) => Join(Crew, does.UserId, CommunityRole.Banned)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<UnbanMemberCommand>(), It.IsAny<CancellationToken>())).Callback((UnbanMemberCommand does, CancellationToken _) => Take(Crew, does.UserId)).Returns(Task.CompletedTask);

        var page = OpenMembers();
        var question = RowWith(page, "PlayerSix").QuerySelector(".piu-confirm")!;
        Assert.Equal(question.Id, RowWith(page, "PlayerSix").QuerySelector("[data-cm-act=Ban]")!.GetAttribute("commandfor"));
        Assert.Equal("Ban PlayerSix from Example Crew?", Words(question.QuerySelector(".words > b")));
        Verify(new BanMemberCommand(Crew, _member), Times.Never());

        await ConfirmAsync(question);
        Verify(new BanMemberCommand(Crew, _member));
        Assert.Equal("Banned", About(RowWith(page, "PlayerSix")));
        Assert.DoesNotContain("PlayerSix", Ranked(page));

        await DoAsync(page, "PlayerSix", "Unban");
        Assert.DoesNotContain("PlayerSix", Names(page));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task ABanThatIsRefusedSaysSoWhereItWasAsked()
    {
        Mixed();
        var me = Player("PlayerEight");
        Join(Crew, me, CommunityRole.Admin, permissions: CommunityPermission.ManageUsers);
        SignIn(me);
        Refuse<BanMemberCommand>();

        var page = OpenMembers();
        await ConfirmAsync(RowWith(page, "PlayerFour").QuerySelector(".piu-confirm")!);

        Assert.StartsWith("failed", RowWith(page, "PlayerFour").QuerySelector(".piu-confirm")!.GetAttribute("data-answer"));
        Assert.Equal("Communities: Could not ban this member.", Words(RowWith(page, "PlayerFour").QuerySelector(".wrong")));
        Assert.StartsWith("Communities: Admin", About(RowWith(page, "PlayerFour")));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-010")]
    public async Task HandingOverTheOnlySeatAsksFirstAndAnswersOnce()
    {
        Mixed();
        SignIn(_creator);

        var page = OpenMembers();
        await DoAsync(page, "PlayerSix", "Make Creator");
        Assert.Equal("open", WishOf(page, "creator"));
        Assert.StartsWith("PlayerSix becomes the creator of this community and you become an admin.", Words(page.Find("[data-cm-dialog=creator] .body")));
        Verify(new TransferCommunityOwnershipCommand(Crew, _member), Times.Never());

        var yes = page.Find("[data-cm-dialog=creator]").QuerySelectorAll("button").Last();
        await yes.ClickAsync(new MouseEventArgs());
        await PressInAsync(page, "[data-cm-dialog=creator]", "Make Creator");

        Verify(new TransferCommunityOwnershipCommand(Crew, _member));
        Assert.Equal("close", WishOf(page, "creator"));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-007")]
    public async Task PermissionsAreTurnedOneByOneAndSavedTogether()
    {
        Mixed();
        SignIn(_creator);
        Mediator.Setup(m => m.Send(It.IsAny<SetMemberPermissionsCommand>(), It.IsAny<CancellationToken>()))
            .Callback((SetMemberPermissionsCommand does, CancellationToken _) => Join(Crew, does.UserId, CommunityRole.Admin, permissions: does.Permissions)).Returns(Task.CompletedTask);

        var page = OpenMembers();
        await DoAsync(page, "PlayerFour", "Edit Permissions");
        Assert.Equal("PlayerFour", Words(page.Find("[data-cm-dialog=permissions] h2")));
        Assert.Equal([true, false, true, false, false, false], page.FindAll("[data-cm-dialog=permissions] input").Select(box => box.HasAttribute("data-on")));
        await page.FindAll("[data-cm-dialog=permissions] input")[5].ChangeAsync(new ChangeEventArgs { Value = true });
        await page.FindAll("[data-cm-dialog=permissions] input")[2].ChangeAsync(new ChangeEventArgs { Value = false });
        await PressInAsync(page, "[data-cm-dialog=permissions]", "Save");

        Verify(new SetMemberPermissionsCommand(Crew, _admin, CommunityPermission.ManageInviteLinks | CommunityPermission.ManageDiscord));
        Assert.Equal("Communities: Admin | Manage invite links · Manage Discord roles", About(RowWith(page, "PlayerFour")));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-016")]
    public async Task AMuteTakesAReasonAndTheRowSaysMuted()
    {
        Mixed();
        SignIn(_creator);
        Mediator.Setup(m => m.Send(It.IsAny<RestrictCommentingCommand>(), It.IsAny<CancellationToken>())).Callback((RestrictCommentingCommand does, CancellationToken _) => Muted.Add(does.UserId)).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<LiftCommentRestrictionCommand>(), It.IsAny<CancellationToken>())).Callback((LiftCommentRestrictionCommand does, CancellationToken _) => Muted.Remove(does.UserId)).Returns(Task.CompletedTask);

        var page = OpenMembers();
        await DoAsync(page, "PlayerSix", "Mute");
        Assert.Equal("Mute PlayerSix", Words(page.Find("[data-cm-dialog=mute] h2")));
        await page.Find("[data-cm-dialog=mute] textarea").ChangeAsync(new ChangeEventArgs { Value = new string('a', 501) });
        await PressInAsync(page, "[data-cm-dialog=mute]", "Mute");
        Mediator.Verify(m => m.Send(It.IsAny<RestrictCommentingCommand>(), It.IsAny<CancellationToken>()), Times.Never);

        await page.Find("[data-cm-dialog=mute] textarea").ChangeAsync(new ChangeEventArgs { Value = "Spam" });
        await PressInAsync(page, "[data-cm-dialog=mute]", "Mute");
        Verify(new RestrictCommentingCommand(IdOf(Crew), _member, "Spam"));
        Assert.Equal("Muted", About(RowWith(page, "PlayerSix")));

        await DoAsync(page, "PlayerSix", "Unmute");
        Assert.Equal("", About(RowWith(page, "PlayerSix")));
    }

    [Theory]
    [InlineData("member")]
    [InlineData("visitor")]
    [InlineData("banned")]
    [InlineData("the site's admin")]
    [InlineData("admin with PromoteAdmins, ManageUsers, ManageChannelSubscriptions, ModerateComments, ManageDiscord")]
    [Trait("Verifies", "MEMBERS-014")]
    [Trait("Verifies", "MEMBERS-016")]
    public void InviteLinksMutesAndReportsStayWithWhoeverMayHandleThem(string reader)
    {
        Mixed();
        var link = Guid.NewGuid();
        Links[link] = null;
        ReadAs(reader);

        var page = OpenMembers();

        Assert.DoesNotContain(link.ToString()[..8], page.Markup);
        if (reader.StartsWith("admin")) return;
        Mediator.Verify(m => m.Send(It.IsAny<GetCommunityCommentRestrictionsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetOpenCommentReportsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-014")]
    [Trait("Verifies", "MEMBERS-017")]
    [Trait("Verifies", "MEMBERS-018")]
    public async Task LinksAreMadeCopiedAndRevokedTheSoonestToExpireFirst()
    {
        Mixed();
        var (always, soon, made) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        (Links[always], Links[soon]) = (null, new DateOnly(2026, 12, 31));
        SignIn(_creator);
        Mediator.Setup(m => m.Send(new CreateInviteLinkCommand(Crew, new DateOnly(2026, 12, 24)), It.IsAny<CancellationToken>())).Callback(() => Links[made] = new DateOnly(2026, 12, 24)).ReturnsAsync(made);
        Mediator.Setup(m => m.Send(It.IsAny<RevokeInviteLinkCommand>(), It.IsAny<CancellationToken>())).Callback((RevokeInviteLinkCommand does, CancellationToken _) => Links.Remove(does.InviteCode)).Returns(Task.CompletedTask);

        var page = OpenMembers();
        Assert.Equal([soon, always], LinksOn(page));
        Assert.Equal([$"{soon.ToString()[..8]}… Expires {new DateOnly(2026, 12, 31):d}", $"{always.ToString()[..8]}… Never expires"], page.FindAll("[data-cm-link]").Select(link => $"{Words(link.QuerySelector("code"))} {Words(link.QuerySelector("span"))}"));

        await page.Find(".cm-newlink input").ChangeAsync(new ChangeEventArgs { Value = "2026-12-24" });
        await PressInAsync(page, ".cm-newlink", "New invite link");
        Assert.Equal([made, soon, always], LinksOn(page));

        foreach (var _ in Links.ToArray()) await PressInAsync(page, "[data-cm-link]", "Communities: Revoke");
        Assert.Equal("No invite links yet — create one to bring people in.", Words(page.Find(".cm-tooling .piu-stack > p")));
    }

    private static Guid[] LinksOn(IRenderedFragment page) => page.FindAll("[data-cm-link] [data-copy]").Select(link => link.GetAttribute("data-copy")!)
        .Select(address => address.StartsWith("https://piuscores.arroweclip.se/Communities/Invite/") ? Guid.Parse(address.Split('/')[^1]) : Guid.Empty).ToArray();

    [Fact]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task ALinkThatIsNotMadeOrNotRevokedSaysSoAndADayThatIsOverOrHalfTypedIsNotAskedFor()
    {
        Mixed();
        Links[Guid.NewGuid()] = null;
        SignIn(_creator);
        Mediator.Setup(m => m.Send(It.IsAny<CreateInviteLinkCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new DeniedFromCommunityException("secret"));
        Mediator.Setup(m => m.Send(It.IsAny<RevokeInviteLinkCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new DeniedFromCommunityException("secret"));

        var page = OpenMembers();
        await PressInAsync(page, ".cm-newlink", "New invite link");
        await PressInAsync(page, "[data-cm-link]", "Communities: Revoke");
        Assert.Contains("Could not create the invite link.", Said());
        Assert.Contains("Could not revoke the invite link.", Said());
        Assert.Single(page.FindAll("[data-cm-link]"));

        await page.Find(".cm-newlink input").ChangeAsync(new ChangeEventArgs { Value = "2026-12-21" });
        await PressInAsync(page, ".cm-newlink", "New invite link");
        await page.Find(".cm-newlink input").ChangeAsync(new ChangeEventArgs { Value = "2026-12-24" });
        await page.Find(".cm-newlink .piu-box").TriggerEventAsync("onwriting", new ScoreTracker.Components.WritingEventArgs { IsHalfTyped = true });
        await PressInAsync(page, ".cm-newlink", "New invite link");
        Mediator.Verify(m => m.Send(It.IsAny<CreateInviteLinkCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-011")]
    public async Task EachSwitchSavesTheDefaultAsSoonAsItIsTurned()
    {
        Mixed();
        Defaults = CommunityPermission.ManageUsers;
        SignIn(_creator);
        Mediator.Setup(m => m.Send(It.IsAny<SetDefaultAdminPermissionsCommand>(), It.IsAny<CancellationToken>())).Callback((SetDefaultAdminPermissionsCommand does, CancellationToken _) => Defaults = does.Permissions).Returns(Task.CompletedTask);

        var page = OpenMembers();
        var switches = page.FindAll(".cm-tooling .cm-switches input");
        Assert.Equal([false, false, true, false, false, false], switches.Select(box => box.HasAttribute("data-on")));
        await Task.WhenAll(page.FindAll(".cm-tooling .cm-switches input")[5].ChangeAsync(new ChangeEventArgs { Value = true }), page.FindAll(".cm-tooling .cm-switches input")[0].ChangeAsync(new ChangeEventArgs { Value = true }));

        Assert.Equal(CommunityPermission.ManageUsers | CommunityPermission.ManageDiscord | CommunityPermission.ManageInviteLinks, Defaults);
        Assert.Equal([true, false, true, false, false, true], page.FindAll(".cm-tooling .cm-switches input").Select(box => box.HasAttribute("data-on")));
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-012")]
    [Trait("Verifies", "MEMBERS-013")]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task PrivacyAndTheLanguageAreSavedAtOnceAndARefusalPutsThemBack()
    {
        Mixed();
        SignIn(_creator);
        Mediator.Setup(m => m.Send(It.IsAny<SetCommunityLanguageCommand>(), It.IsAny<CancellationToken>())).Callback((SetCommunityLanguageCommand does, CancellationToken _) => Language = does.Culture).Returns(Task.CompletedTask);
        Refuse<SetCommunityPrivacyCommand>();

        var page = OpenMembers();
        Assert.Equal(["Communities: None", "English", "Español (México)", "Español (España)", "Português", "한국어", "日本語", "Français", "Italiano", "Murloc"], page.FindAll("[data-cm-language] option").Select(Words));
        await page.Find("[data-cm-language] select").ChangeAsync(new ChangeEventArgs { Value = page.FindAll("[data-cm-language] option")[5].GetAttribute("value") });
        Verify(new SetCommunityLanguageCommand(Crew, "ko-KR"));
        await page.Find("[data-cm-language] select").ChangeAsync(new ChangeEventArgs { Value = "" });
        Verify(new SetCommunityLanguageCommand(Crew, null));

        var privacies = page.FindAll("[data-cm-privacy] input");
        await privacies[2].ChangeAsync(new ChangeEventArgs { Value = privacies[2].GetAttribute("value") });
        Verify(new SetCommunityPrivacyCommand(Crew, CommunityPrivacyType.Private));
        Assert.Contains("Communities: Could not change privacy.", Said());
        Assert.Equal([false, true, false], page.FindAll("[data-cm-privacy] input").Select(box => box.HasAttribute("data-on")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "MEMBERS-015")]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task DeletingAsksFirstAndEndsOnTheMap(bool works)
    {
        Mixed();
        SignIn(_creator);
        if (!works) Refuse<DeleteCommunityCommand>();

        var page = OpenMembers();
        var dialog = page.Find("[data-cm-dialog=delete]");
        Assert.Equal(dialog.Id, page.Find(".cm-tooling .piu-btn[data-tone=danger]").GetAttribute("commandfor"));
        Assert.Contains("Delete this community and everything in it? This cannot be undone.", Words(dialog));
        await PressInAsync(page, "[data-cm-dialog=delete]", "Delete Community");
        Verify(new DeleteCommunityCommand(Crew), Times.Never());

        await dialog.TriggerEventAsync("onopenchanged", new ScoreTracker.Components.OpenChangedEventArgs { Id = dialog.Id!, Open = true });
        await PressInAsync(page, "[data-cm-dialog=delete]", "Delete Community");
        await PressInAsync(page, "[data-cm-dialog=delete]", "Delete Community");

        Verify(new DeleteCommunityCommand(Crew));
        Assert.Equal(works, Services.GetRequiredService<Bunit.TestDoubles.FakeNavigationManager>().Uri.EndsWith("/Communities"));
        Assert.Equal(!works, Said().Contains("Could not delete the community."));
    }

    [Theory]
    [InlineData(CommunityPrivacyType.Public, "It’s open: you can join again whenever you like.")]
    [InlineData(CommunityPrivacyType.PublicWithCode, "You’ll need an invite link to come back.")]
    [InlineData(CommunityPrivacyType.Private, "You’ll need an invite link to come back.")]
    public async Task LeavingAsksAtTheEndOfTheTab(CommunityPrivacyType privacy, string note)
    {
        Mixed(privacy);
        SignIn(_member);
        Mediator.Setup(m => m.Send(It.IsAny<LeaveCommunityCommand>(), It.IsAny<CancellationToken>())).Callback((LeaveCommunityCommand _, CancellationToken _) => Take(Crew, _member)).Returns(Task.CompletedTask);

        var page = OpenMembers();
        Assert.Equal($"Leave Example Crew? {note}", string.Join(" ", page.FindAll(".cm-bye .words > :not(.wrong)").Select(Words)));
        await ConfirmAsync(page.Find(".cm-bye"));

        Verify(new LeaveCommunityCommand(Crew, null));
        if (privacy == CommunityPrivacyType.Private)
        {
            Assert.EndsWith("/Communities", Services.GetRequiredService<Bunit.TestDoubles.FakeNavigationManager>().Uri);
            return;
        }

        Assert.DoesNotContain("PlayerSix", Names(page));
        Assert.Empty(page.FindAll(".cm-bye"));
        Assert.Contains("You’ve left Example Crew.", Said());
    }

    [Fact]
    [Trait("Verifies", "CMOD-008")]
    public async Task AReportNamesTheChartBothSidesAndTheReasonAndCanBeDismissedOnce()
    {
        Mixed();
        SignIn(_creator);
        var chart = new SharedKernel.Models.Chart(Guid.NewGuid(), MixEnum.Phoenix2, new SharedKernel.Models.Song("STAGER", SongType.Arcade, new Uri("https://example.invalid/song.png"), TimeSpan.FromMinutes(2), "Artist", null), ChartType.Single, 19, MixEnum.Phoenix2, null, null);
        Charts.Add(chart);
        var (here, elsewhere) = (new ReportedCommentRecord(Guid.NewGuid(), Guid.NewGuid(), chart.Id, IdOf(Crew), Crew, _member, "PlayerSix", "PlayerFour", CommentReportReason.OffTopic, Now),
            new ReportedCommentRecord(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), IdOf(Crew), Crew, _member, null, null, CommentReportReason.WrongInformation, Now));
        Reports.AddRange([here, elsewhere]);
        Mediator.Setup(m => m.Send(It.IsAny<DismissCommentReportCommand>(), It.IsAny<CancellationToken>())).Callback(() => Reports.Remove(elsewhere)).ThrowsAsync(new CommentNotAllowedException("secret"));

        var page = OpenMembers();
        Assert.Equal("2", Words(page.Find("[data-cm-reports] > summary small")));
        Assert.Equal(("STAGER", "PlayerSix — reported by PlayerFour | Off topic", "Communities: Open, Communities: Dismiss"), PartsOf(page.FindAll(".cm-report")[0]));
        Assert.Equal((null, "From another mix | a deleted user — reported by a deleted user | Wrong information", "Communities: Dismiss"), PartsOf(page.FindAll(".cm-report")[1]));

        await page.FindAll(".cm-report")[1].QuerySelector("button")!.ClickAsync(new MouseEventArgs());
        Verify(new DismissCommentReportCommand(elsewhere.ReportId, CommentReportQueue.Community));
        Assert.Contains("Something went wrong.", Said());
        Assert.DoesNotContain("secret", Said());
        Assert.Single(page.FindAll(".cm-report"));
    }

    private static (string? Chart, string Words, string Buttons) PartsOf(IElement report) => (report.QuerySelector(".piu-chartname .name")?.TextContent,
        string.Join(" | ", report.QuerySelectorAll("p").Select(Words)), string.Join(", ", report.QuerySelectorAll("button").Select(Words)));

    [Theory]
    [InlineData(Crew)]
    [InlineData("Peru")]
    public void ACommunityThatIsThereTwiceOpensOnMembersAllTheSame(string community)
    {
        IsEverythingThereTwice = true;
        var me = Player("PlayerOne", 16_000, country: "Peru");
        Community(community, owner: me, members: me);
        SignIn(me);

        Assert.Equal(["PlayerOne"], Names(OpenMembers(community)));
    }

    [Fact]
    public void NamesFullOfMarkupStayNames()
    {
        const string name = "<img src=x onerror=alert(1)>";
        var (me, stranger) = (Player("PlayerOne"), Player(name));
        Community(name, CommunityPrivacyType.Private, me, members: [me, stranger]);
        SignIn(me);

        var page = OpenMembers(name);

        Assert.Equal([name, "PlayerOne"], Names(page).Order(StringComparer.Ordinal));
        Assert.Equal($"Ban {name} from {name}?", Words(RowWith(page, name).QuerySelector(".piu-confirm .words > b")));
        Assert.Empty(page.FindAll("img[onerror]"));
    }
}
