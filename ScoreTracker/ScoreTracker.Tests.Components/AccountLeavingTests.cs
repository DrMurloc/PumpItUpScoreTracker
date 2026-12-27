using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services.Localization;
using Xunit;
using Button = ScoreTracker.Components.Button;

namespace ScoreTracker.Tests.Components;

public sealed class AccountLeavingTests : AccountTestBase
{
    private readonly Dictionary<string, List<CommunityMemberRecord>> _communities = new();
    private readonly List<ToolRecord> _tools = new();

    public AccountLeavingTests()
    {
        Answer<GetAccountDeletionBlockersQuery, IReadOnlyList<OwnedCommunityRecord>>(_ => Mine());
        Answer<GetCommunityRosterQuery, IEnumerable<CommunityMemberRecord>>(query => _communities[query.CommunityName].ToArray());
        Answer<GetMyToolsQuery, IReadOnlyList<ToolRecord>>(_ => _tools.ToArray());
        Answer<RequestAccountDeletionCommand, AccountDeletionResult>(_ => Mine() is { Length: > 0 } mine
            ? new AccountDeletionResult(AccountDeletionOutcome.BlockedByOwnedCommunities, OwnedCommunities: mine)
            : new AccountDeletionResult(AccountDeletionOutcome.Scheduled, Clock.GetUtcNow().AddDays(7)));
        Mediator.Setup(m => m.Send(It.IsAny<TransferCommunityOwnershipCommand>(), It.IsAny<CancellationToken>())).Callback((TransferCommunityOwnershipCommand command, CancellationToken _) =>
        {
            var roster = _communities[command.CommunityName];
            roster[roster.FindIndex(member => member.UserId == MyId)] = Member("NIGHTJAR", CommunityRole.Admin) with { UserId = MyId };
        }).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.IsAny<DeleteCommunityCommand>(), It.IsAny<CancellationToken>())).Callback((DeleteCommunityCommand command, CancellationToken _) => _communities.Remove(command.CommunityName)).Returns(Task.CompletedTask);
    }

    private OwnedCommunityRecord[] Mine() => _communities.Where(community => community.Value.Any(member => member.UserId == MyId && member.Role == CommunityRole.Creator))
        .Select(community => new OwnedCommunityRecord(community.Key, community.Value.Count, community.Value.Count(member => member.Role == CommunityRole.Admin))).ToArray();

    private static CommunityMemberRecord Member(string name, CommunityRole role = CommunityRole.Member) =>
        new(Guid.NewGuid(), name, new Uri($"https://example.invalid/{name}.png"), role, CommunityPermission.None, false);

    private void IMade(string community, params CommunityMemberRecord[] others) => _communities[community] = [Member("NIGHTJAR", CommunityRole.Creator) with { UserId = MyId }, .. others];

    private void IMadeTheTool(string name, int players) => _tools.Add(new ToolRecord(Guid.NewGuid(), MyId, "NIGHTJAR", name, null, null, default, false, default, null, Array.Empty<MixEnum>(), players, default, null, null, null, null, false, false, null, null, null, true, null, null, default, true, false));

    private object[] Sent => Mediator.Invocations.Select(call => call.Arguments[0]).Where(sent => sent is TransferCommunityOwnershipCommand or DeleteCommunityCommand or RequestAccountDeletionCommand).ToArray();

    private string LastDay => LongDate.WithTheWeekday(DateOnly.FromDateTime(Clock.GetUtcNow().AddDays(7).LocalDateTime));

    private static string Flat(IElement element) => string.Join(" ", element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Heading(IRenderedFragment page) => page.Find(".ac-pane figcaption b").TextContent;

    private static string Corner(IRenderedFragment page) => page.Find(".ac-pane figcaption [role=status]").TextContent.Trim();

    private static string[] Week(IRenderedFragment page) => page.FindAll(".ac-week li").Select(Flat).ToArray();

    private static string[] Seats(IRenderedFragment page) => page.FindAll(".ac-seats li").Select(seat => string.Join(" ", seat.Children.Select(Flat))).ToArray();

    private static IElement Act(IRenderedFragment page, string words) => page.FindAll(".ac-pane .piu-btn").First(button => Flat(button) == words);

    private static Task Press(IRenderedFragment page, string words) => Act(page, words).ClickAsync(new MouseEventArgs());

    private static Task Type(IRenderedFragment page, string words) => page.Find(".ac-pane .piu-field input").ChangeAsync(new() { Value = words });

    private Task Choose(IRenderedFragment page, string community, string name)
    {
        var member = _communities[community].Single(each => each.Name == name).UserId;
        return page.InvokeAsync(() => page.FindComponents<ScoreTracker.Components.Select<Guid?>>().Single(select => select.Instance.Items.Any(item => item.Value == member)).Instance.ValueChanged.InvokeAsync(member));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-012")]
    public async Task LeavingStandsBehindDeletingAndShowsTheWeekWithItsRealDay()
    {
        var page = Open("/Account?open=delete");
        await Press(page, "Delete my account");

        Assert.Equal("Delete your account", page.Find("dialog .head h2").TextContent);
        Assert.Equal("Everything goes: scores, history, votes, tournament results, communities, and the account itself. You have seven days to change your mind.", page.Find(".ac-lede").TextContent);
        Assert.Equal(("What happens, and when", "Only you see this"), (Heading(page), Corner(page)));
        Assert.Equal(new[]
        {
            "As soon as you confirm You’re off every board and your page is hidden. Your game tag is cleared, and you’re signed out everywhere.",
            $"Until {LastDay} Sign in and cancel, and your profile is back as it was.", "After that Everything is deleted, and nobody can bring it back."
        }, Week(page));
        Assert.Empty(page.FindAll(".ac-pane .piu-notice"));

        await Type(page, "NIGHTJAR");
        await Press(page, "Cancel");
        Assert.Equal("Scores kept, by mix", Heading(page));
        await page.InvokeAsync(() => page.FindComponent<ScoreTracker.Web.Components.Account.Settings.AccountPage>().Instance.OpenAsync(ScoreTracker.Web.Components.Account.Settings.LeaveSetting.Setting));
        Assert.True(Act(page, "Delete my account").HasAttribute("disabled"));
        Assert.Empty(Sent);
    }

    [Theory]
    [Trait("Verifies", "DELDATA-012")]
    [InlineData("NIGHTJAR", true)]
    [InlineData(" nightjar ", true)]
    [InlineData("NIGHTJA", false)]
    [InlineData("NIGHT JAR", false)]
    [InlineData("", false)]
    public async Task OnlyTheUsernameTurnsTheButtonOn(string typed, bool isOn)
    {
        var page = Open("/Account?open=leave");
        Assert.Equal("Type NIGHTJAR to confirm", Flat(page.Find(".ac-pane .piu-field label")));

        await Type(page, typed);
        Assert.Equal(isOn, !Act(page, "Delete my account").HasAttribute("disabled"));
        await Press(page, "Delete my account");
        await page.InvokeAsync(() => page.FindComponents<Button>().Single(button => Flat(button.Find(".piu-btn")) == "Delete my account").Instance.OnClick.InvokeAsync());

        Assert.Equal(isOn ? new object[] { new RequestAccountDeletionCommand(MyId) } : [], Sent);
        Assert.Equal(isOn, Nav.Uri.EndsWith("/Logout/Leaving", StringComparison.Ordinal));
        if (isOn) Assert.True(Nav.History.First().Options.ForceLoad);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-012")]
    [Trait("Verifies", "SHARE-012")]
    public void AToolMakerReadsWhichToolsStopForHowManyAndUntilWhenTheyWork()
    {
        IMadeTheTool("Arrow Count", 1_048);
        IMadeTheTool("Set Planner", 1);

        var page = Open("/Account?open=leave");

        Assert.Equal("Your community tools stop working", page.Find(".ac-pane .piu-notice b").TextContent);
        Assert.Equal(new[] { "Arrow Count: 1,048 players lose access", "Set Planner: 1 player loses access", $"They go on working until {LastDay}" },
            page.Find(".ac-pane .piu-notice p").TextContent.Split('.', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        Assert.EndsWith("Your tools go on working.", Week(page)[1]);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public void ACreatorSeesWhoRunsWhatTheyMadeAndCannotConfirm()
    {
        IMade("Step Club", Member("Marisol", CommunityRole.Admin), Member("HOLDTIGHT"), Member("Banished", CommunityRole.Banned), Member("OTTERPOP", CommunityRole.Admin));
        IMade("Bracket Night");
        IMade("Old Feud", Member("Banished", CommunityRole.Banned));

        var page = Open("/Account?open=leave");

        Assert.Equal("Who runs what you made", Heading(page));
        Assert.Equal(new[] { "Bracket Night 1 member · 0 admins NIGHTJAR Nobody left", "Old Feud 1 member · 0 admins NIGHTJAR Nobody left", "Step Club 4 members · 2 admins NIGHTJAR" }, Seats(page));
        Assert.StartsWith("Hand over your communities first You’re the creator of 3 communities. Someone has to own them, so pick a new creator for each, or delete it if you’re the only one left.", Flat(page.Find(".ac-handover")));
        Assert.Contains("Communities you’ve only joined are fine. You can’t transfer those, and they don’t block anything.", page.Find(".ac-pane").TextContent);
        Assert.Equal(new[] { "Marisol, admin", "OTTERPOP, admin", "HOLDTIGHT" }, page.FindComponent<ScoreTracker.Components.Select<Guid?>>().Instance.Items.Select(item => item.Note == null ? item.Words : $"{item.Words}, {item.Note}"));
        Assert.DoesNotContain(page.FindAll(".ac-pane .piu-btn"), button => Flat(button) == "Delete my account");
        Assert.Empty(page.FindAll(".ac-week, .ac-pane input"));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public async Task ThePickShowsInTheWindowMakeCreatorHandsOverAndAfterTheLastOneThePageGoesOn()
    {
        IMade("Step Club", Member("Marisol", CommunityRole.Admin), Member("HOLDTIGHT"));
        IMade("Bracket Night");
        var marisol = _communities["Step Club"][1].UserId;
        var page = Open("/Account?open=leave");
        Assert.DoesNotContain(page.FindAll(".ac-pane .piu-btn"), button => Flat(button) == "Make Creator");

        await Choose(page, "Step Club", "Marisol");
        Assert.Equal("Step Club 3 members · 1 admin NIGHTJAR Marisol", Seats(page)[1]);
        Assert.Equal("NIGHTJAR", page.FindAll(".ac-seats li")[1].QuerySelector("s")!.TextContent);
        Assert.Contains("Marisol becomes the creator of this community and you become an admin. There is only one creator seat, so you can’t take it back yourself.", Flat(page.FindAll(".ac-seat")[1]));
        Assert.Empty(Sent);

        await Press(page, "Make Creator");
        Assert.Equal(new TransferCommunityOwnershipCommand("Step Club", marisol), Assert.Single(Sent));
        Assert.Equal("Marisol runs Step Club now", Corner(page));
        Assert.StartsWith("Hand over your communities first You’re the creator of 1 community. Someone has to own it, so pick a new creator, or delete it if you’re the only one left.", Flat(page.Find(".ac-handover")));

        Assert.Equal(("Delete this community and everything in it?", "This cannot be undone."), (page.Find(".ac-seat .ask b").TextContent, page.Find(".ac-seat .ask small").TextContent));
        await page.Find(".ac-seat [data-yes]").ClickAsync(new MouseEventArgs());

        Assert.Equal(new DeleteCommunityCommand("Bracket Night"), Sent[1]);
        Assert.Equal(("What happens, and when", "Community deleted"), (Heading(page), Corner(page)));
        Assert.Equal("Type NIGHTJAR to confirm", Flat(page.Find(".ac-pane .piu-field label")));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public async Task ACommunityGoesToWhomTheButtonStoodForAndASecondPressFindsNothingToDo()
    {
        IMade("Step Club", Member("Marisol", CommunityRole.Admin), Member("HOLDTIGHT"));
        var holdtight = _communities["Step Club"][2].UserId;
        var page = Open("/Account?open=leave");
        await Choose(page, "Step Club", "HOLDTIGHT");
        var whatItSaid = MakeCreator();

        await Choose(page, "Step Club", "Marisol");
        Assert.NotSame(whatItSaid, MakeCreator());
        await page.InvokeAsync(() => whatItSaid.OnClick.InvokeAsync());
        await page.InvokeAsync(() => whatItSaid.OnClick.InvokeAsync());

        Assert.Equal(new TransferCommunityOwnershipCommand("Step Club", holdtight), Assert.Single(Sent));
        Assert.Equal("HOLDTIGHT runs Step Club now", Corner(page));

        Button MakeCreator() => page.FindComponents<Button>().Single(button => Flat(button.Find(".piu-btn")) == "Make Creator").Instance;
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public async Task ACommunitySomebodyJoinedInTheMeantimeIsNotDeletedAndOffersThemInstead()
    {
        IMade("Bracket Night");
        var page = Open("/Account?open=leave");
        _communities["Bracket Night"].Add(Member("Marisol"));

        await page.Find(".ac-seat [data-yes]").ClickAsync(new MouseEventArgs());

        Assert.Empty(Sent);
        Assert.Equal("Marisol", Assert.Single(page.FindComponent<ScoreTracker.Components.Select<Guid?>>().Instance.Items).Words);
        Assert.Equal("Only you see this", Corner(page));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public async Task SomebodyWhoCannotTakeACommunityAnyMoreIsNotOfferedAgainAndTheNameLeadsToItsMembers()
    {
        IMade("Step & Club", Member("Marisol"));
        Mediator.Setup(m => m.Send(It.IsAny<TransferCommunityOwnershipCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=leave");
        Assert.Equal(("Step & Club", "/Community/Members?CommunityName=Step%20%26%20Club"), (page.Find(".ac-seat h4 a").TextContent, page.Find(".ac-seat h4 a").GetAttribute("href")));
        await Choose(page, "Step & Club", "Marisol");
        _communities["Step & Club"].RemoveAt(1);

        await Press(page, "Make Creator");

        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.Equal("Step & Club 1 member · 0 admins NIGHTJAR Nobody left", Assert.Single(Seats(page)));
        Assert.DoesNotContain(page.FindAll(".ac-pane .piu-btn"), button => Flat(button) == "Make Creator");
        Assert.Contains(page.FindAll(".ac-seat .piu-btn"), button => Flat(button) == "Delete Community");
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public void TheMembersOfYourCommunitiesAreReadOneCommunityAfterTheOther()
    {
        foreach (var name in new[] { "Bracket Night", "Old Feud", "Step Club" }) IMade(name, Member("Marisol"));
        var answers = new List<TaskCompletionSource<IEnumerable<CommunityMemberRecord>>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityRosterQuery>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            answers.Add(new TaskCompletionSource<IEnumerable<CommunityMemberRecord>>());
            return answers[^1].Task;
        });

        var page = Open("/Account?open=leave");

        for (var read = 1; read <= 3; read++)
        {
            Assert.Equal(read, answers.Count);
            answers[^1].SetResult(Array.Empty<CommunityMemberRecord>());
            page.WaitForState(() => answers.Count > read || page.FindAll(".ac-seat").Count == 3);
        }
    }

    [Theory]
    [Trait("Verifies", "DELDATA-011")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OnceTheSettingIsLeftNoMoreMembersAreReadAndNoCommunityIsDeleted(bool isDeleting)
    {
        foreach (var name in new[] { "Bracket Night", "Old Feud", "Step Club" }) IMade(name);
        var (reads, reading) = (0, new TaskCompletionSource());
        var page = isDeleting ? Open("/Account?open=leave") : null;
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityRosterQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<IEnumerable<CommunityMemberRecord>> query, CancellationToken _) =>
        {
            reads++;
            await reading.Task;
            return _communities[((GetCommunityRosterQuery)query).CommunityName];
        });
        var pressed = page?.Find(".ac-seat [data-yes]").ClickAsync(new MouseEventArgs()) ?? Task.CompletedTask;
        page ??= Open("/Account?open=leave");

        await page.Find("[data-row=theme] button.title").ClickAsync(new MouseEventArgs());
        await page.InvokeAsync(reading.SetResult);
        await pressed;

        Assert.Equal(1, reads);
        Assert.Empty(Sent);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public void MembersThePageDoesNotSeeKeepACommunityFromLookingEmpty()
    {
        IMade("Step Club", Member("Marisol"));
        Answer<GetCommunityRosterQuery, IEnumerable<CommunityMemberRecord>>(_ => Array.Empty<CommunityMemberRecord>());

        var page = Open("/Account?open=leave");

        Assert.DoesNotContain("Nobody left", page.Find(".ac-pane").TextContent);
        Assert.DoesNotContain("Delete Community", page.Find(".ac-pane").TextContent);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-011")]
    public async Task ACommunityMadeInAnotherTabStopsTheDeletionAndAsksToBeHandedOver()
    {
        var page = Open("/Account?open=leave");
        await Type(page, "NIGHTJAR");
        IMade("Step Club", Member("Marisol"));

        await Press(page, "Delete my account");

        Assert.Equal(new RequestAccountDeletionCommand(MyId), Assert.Single(Sent));
        Assert.DoesNotContain("Logout", Nav.Uri);
        Assert.Equal(("Who runs what you made", "Step Club 2 members · 0 admins NIGHTJAR"), (Heading(page), Seats(page).Single()));

        await Choose(page, "Step Club", "Marisol");
        await Press(page, "Make Creator");
        Assert.True(Act(page, "Delete my account").HasAttribute("disabled"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-023")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WhatBreaksIsSaidAndNobodyIsSignedOut(bool isLeaving)
    {
        Mediator.Setup(m => m.Send(It.IsAny<RequestAccountDeletionCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        Mediator.Setup(m => m.Send(It.IsAny<TransferCommunityOwnershipCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        if (!isLeaving) IMade("Step Club", Member("Marisol"));
        var page = Open("/Account?open=leave");
        await (isLeaving ? Type(page, "NIGHTJAR") : Choose(page, "Step Club", "Marisol"));

        await Press(page, isLeaving ? "Delete my account" : "Make Creator");

        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.DoesNotContain("Logout", Nav.Uri);
        Assert.Equal((false, null), (Act(page, isLeaving ? "Delete my account" : "Make Creator").HasAttribute("disabled"), Act(page, isLeaving ? "Delete my account" : "Make Creator").GetAttribute("aria-busy")));
    }

    [Fact]
    [Trait("Verifies", "DELDATA-010")]
    public void TheAddressOpensDeletingForTheMaintainerInstead()
    {
        Me = TheMaintainer;

        var page = Open("/Account?open=leave");

        Assert.Equal("Delete scores and other data", page.Find("dialog .head h2").TextContent);
        Assert.DoesNotContain("Delete my account", page.Find(".ac-pane").TextContent);
    }

    [Fact]
    [Trait("Verifies", "DELDATA-012")]
    [Trait("Verifies", "DELDATA-016")]
    public async Task InTheWeekItShowsTheWeekOnceAndCancellingBringsTheWayToConfirmBack()
    {
        var asked = Clock.GetUtcNow().AddDays(-2);
        Leaving = new PendingAccountDeletion(asked, asked + PendingAccountDeletion.GracePeriod);
        Answer<GetUserByIdQuery, Domain.Models.User?>(_ => Me);
        Mediator.Setup(m => m.Send(It.IsAny<CancelAccountDeletionCommand>(), It.IsAny<CancellationToken>())).Callback(() => Leaving = null).Returns(Task.CompletedTask);
        JSInterop.SetupModule("./js/helpers.js").SetupVoid("refreshLogin").SetVoidResult();

        var page = Open("/Account?open=leave");

        var day = LongDate.WithTheWeekday(DateOnly.FromDateTime(asked.AddDays(7).LocalDateTime));
        Assert.Equal("The week you’re in", Heading(page));
        Assert.StartsWith(LongDate.WithTheWeekday(DateOnly.FromDateTime(asked.LocalDateTime)), Week(page)[0]);
        Assert.StartsWith($"Until {day}", Week(page)[1]);
        Assert.Empty(page.FindAll(".ac-notices, .ac-pane input"));
        Assert.Contains(day, Assert.Single(page.FindAll(".piu-notice")).TextContent);

        await page.Find(".ac-pane .piu-notice .piu-btn").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new CancelAccountDeletionCommand(MyId), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("What happens, and when", Heading(page));
        Assert.Equal("Type NIGHTJAR to confirm", Flat(page.Find(".ac-pane .piu-field label")));
        Assert.Empty(page.FindAll(".piu-notice"));
    }
}
