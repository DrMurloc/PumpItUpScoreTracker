using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MediatR;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.EventCompetition.Contracts.Commands;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Randomizer;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class ManageTournamentTests : TournamentTestBase
{
    private const string AChannel = "1187420553911234567";

    private readonly List<TournamentRoleInviteRecord> _invites = [];
    private readonly Dictionary<User, TournamentRole> _staff = [];

    public ManageTournamentTests()
    {
        Holds(TournamentRole.HeadTournamentOrganizer);
        _staff[APlayer("KAIJU7")] = TournamentRole.Assistant;
        _staff[APlayer("TOMOBOT")] = TournamentRole.TournamentOrganizer;
        _staff[Owner] = TournamentRole.HeadTournamentOrganizer;
        Answer<GetTournamentRolesQuery, IEnumerable<UserTournamentRole>>((_, _) => Task.FromResult(_staff.Select(one => new UserTournamentRole(Tournament, one.Key.Id, one.Value)).ToArray().AsEnumerable()));
        Answer<GetUsersByIdsQuery, IReadOnlyList<User>>((asked, _) => Task.FromResult<IReadOnlyList<User>>(_staff.Keys.Where(player => asked.UserIds.Contains(player.Id)).ToArray()));
        Answer<GetCountryImagesQuery, IReadOnlyDictionary<Name, Uri>>((_, _) => Task.FromResult<IReadOnlyDictionary<Name, Uri>>(new Dictionary<Name, Uri>()));
        Answer<GetTournamentRoleInvitesQuery, IEnumerable<TournamentRoleInviteRecord>>((_, _) => Task.FromResult(_invites.ToArray().AsEnumerable()));
        Answer<CreateTournamentRoleInviteCommand, Guid>(async (asked, _) =>
        {
            Sent.Add(asked);
            if (Refusal != null) throw Refusal;
            if (Line != null) await Line.Task;
            _invites.Add(new TournamentRoleInviteRecord(Guid.NewGuid(), Tournament, asked.Role, asked.ExpiresAt));
            return _invites[^1].Token;
        });
        Does<DeleteTournamentRoleInviteCommand>(asked =>
        {
            Sent.Add(asked);
            _invites.RemoveAll(invite => invite.Token == asked.Token);
            return Task.CompletedTask;
        });
        Does<RemoveTournamentRoleCommand>(asked =>
        {
            Sent.Add(asked);
            if (Refusal != null) throw Refusal;
            _staff.Remove(_staff.Keys.Single(player => player.Id == asked.UserId));
            return Task.CompletedTask;
        });
        Does<SetTournamentDiscordChannelCommand>(asked =>
        {
            Sent.Add(asked);
            Channel = asked.ChannelId;
            return Task.CompletedTask;
        });
    }

    [Fact]
    [Trait("Verifies", "TOURN-012")]
    [Trait("Verifies", "TOURN-004")]
    public async Task TheStaffIsListedByRoleInOneQuestionAndARemoveAsksFirst()
    {
        var page = await OpenItAsync();

        Assert.Equal([$"{Owner.Name} Head TO", "TOMOBOT Role: TO", "KAIJU7 Assistant"], StaffOn(page));
        Mediator.Verify(m => m.Send(It.IsAny<GetUsersByIdsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(["Remove TOMOBOT?", "Remove KAIJU7?"], page.FindAll(".rz-staff .words b[id]").Select(question => question.TextContent));
        Assert.Empty(Sent);

        await PressAsync(page, ".rz-staff li:last-child [data-yes]");

        Assert.IsType<RemoveTournamentRoleCommand>(Sent.Single());
        Assert.Equal([$"{Owner.Name} Head TO", "TOMOBOT Role: TO"], StaffOn(page));
    }

    [Fact]
    [Trait("Verifies", "TOURN-005")]
    [Trait("Verifies", "RAND-029")]
    public async Task CreateInvitePressedTwiceMakesOneLinkThatIsCopied()
    {
        JSInterop.SetupModule("./js/tournament.js").Setup<bool>("copies", _ => true).SetResult(true);
        Line = new TaskCompletionSource();
        var page = await OpenItAsync();

        var (first, second) = (InviteAsync(page), InviteAsync(page));
        Line.SetResult();
        await Task.WhenAll(first, second);
        await InviteAsync(page);

        Assert.Equal(new CreateTournamentRoleInviteCommand(Tournament, TournamentRole.Assistant, Clock.Now.AddDays(7)), Sent.Single());
        var link = $"http://localhost/Tournament/Join/{_invites.Single().Token}";
        Assert.Equal(link, JSInterop.Invocations["copies"].Single().Arguments[0]);
        Assert.Equal(["Link copied"], Said);
        var row = page.Find("#rz-manage .piu-listrow");
        Assert.Equal(("Assistant", link, "Link copied"), (row.QuerySelector(".title")!.TextContent, row.QuerySelector("[data-copy]")!.GetAttribute("data-copy"), row.QuerySelector("[data-copy]")!.GetAttribute("data-said")));
        Assert.Equal(("Expires {0}", "2027-01-04T12:00:00Z"), (row.QuerySelector("time")!.GetAttribute("data-prefix"), row.QuerySelector("time")!.GetAttribute("datetime")));

        Clock.Goes(1);
        await PickAsync(page, "Role: TO", "No expiry");
        await InviteAsync(page);
        Assert.Equal(new CreateTournamentRoleInviteCommand(Tournament, TournamentRole.TournamentOrganizer, null), Sent[^1]);
        Assert.Equal("Role: TO No expiry", $"{page.FindAll("#rz-manage .piu-listrow .title")[1].TextContent} {page.FindAll("#rz-manage .piu-listrow .note")[1].TextContent}");

        await PressAsync(page, "#rz-manage [aria-label=Revoke]");
        Assert.Equal(TournamentRole.TournamentOrganizer, _invites.Single().Role);
        Assert.Single(page.FindAll("#rz-manage .piu-listrow"));
    }

    [Fact]
    [Trait("Verifies", "TOURN-005")]
    public async Task ALinkTheBrowserWouldNotCopyIsNotCalledCopiedAndStandsInTheList()
    {
        JSInterop.SetupModule("./js/tournament.js").Setup<bool>("copies", _ => true).SetResult(false);
        _invites.Add(new TournamentRoleInviteRecord(Guid.NewGuid(), Tournament, TournamentRole.Assistant, Clock.Now.AddDays(-1)));
        var page = await OpenItAsync();

        await InviteAsync(page);

        Assert.Empty(Said);
        Assert.Equal(2, page.FindAll("#rz-manage .piu-listrow [data-copy]").Count);
    }

    [Fact]
    [Trait("Verifies", "TOURN-007")]
    [Trait("Verifies", "TOURN-012")]
    [Trait("Verifies", "TDRAW-014")]
    public async Task AChannelHoldsAtOnceAndAnythingElseIsRefused()
    {
        var match = AMatch("Quarterfinals #1");
        var page = await OpenItAsync();

        foreach (var wrong in new[] { "#draws", "-5", "+5", "1187 420", "99999999999999999999999" })
        {
            await SaveTheChannelAsync(page, wrong);
            Assert.Equal("That doesn't look like a channel ID — right-click the channel in Discord and Copy Channel ID", page.Find("#rz-manage .error").TextContent.Trim());
        }

        Assert.Empty(Sent);
        await SaveTheChannelAsync(page, $" {AChannel} ");
        Assert.Equal(new SetTournamentDiscordChannelCommand(Tournament, ulong.Parse(AChannel)), Sent.Single());
        await PressTheMatchAsync(page, "Quarterfinals #1");
        Assert.Contains(page.FindAll(".rz-acts [role=menuitem]"), row => row.TextContent.Trim() == "Push to Discord");

        await TurnAsync(page, ManageTournament.Name, false);
        await TurnAsync(page, ManageTournament.Name, true);
        Assert.Equal(AChannel, page.Find("#rz-manage input[type=text]").GetAttribute("value"));
        await SaveTheChannelAsync(page, "  ");
        Assert.Equal((new SetTournamentDiscordChannelCommand(Tournament, null), null), (Sent[^1], Channel));
        Assert.Equal(["Discord channel saved", "Discord channel cleared"], Said);
        Assert.DoesNotContain(page.FindAll(".rz-acts [role=menuitem]"), row => row.TextContent.Trim() == "Push to Discord");
        Assert.NotNull(match);
    }

    [Fact]
    [Trait("Verifies", "TOURN-004")]
    [Trait("Verifies", "TOURN-012")]
    public async Task WhoeverIsNoLongerTheHeadReadsWhyAndTheWindowGoes()
    {
        var page = await OpenItAsync();
        _staff[Owner] = TournamentRole.Assistant;
        Refusal = new NotAuthorizedException("remove this tournament's staff");

        await PressAsync(page, ".rz-staff li:last-child [data-yes]");

        Assert.Equal(["User is not authorized to remove this tournament's staff."], Said);
        Assert.Equal(3, _staff.Count);
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("#rz-manage, [commandfor=rz-manage]")));
        Assert.NotEmpty(page.FindAll("[commandfor=rz-new]"));
    }

    private static User APlayer(string name) => new(Guid.NewGuid(), name, true, null, new Uri("https://example.invalid/a.png"), null);

    private async Task<IRenderedComponent<TheTournament>> OpenItAsync()
    {
        var page = Open();
        await TurnAsync(page, ManageTournament.Name, true);
        page.WaitForElement(".rz-staff li");
        return page;
    }

    private static string[] StaffOn(IRenderedFragment page) => page.FindAll(".rz-staff > li").Select(member => $"{member.QuerySelector(".piu-player .name")!.TextContent} {member.QuerySelector(":scope > small")!.TextContent}").ToArray();

    private static Task InviteAsync(IRenderedFragment page) => PressAsync(page, ".rz-invite > .piu-btn");

    private static async Task PickAsync(IRenderedFragment page, string role, string days)
    {
        var picked = page.FindAll(".rz-invite label").Single(label => label.TextContent.Trim() == role).QuerySelector("input")!;
        await page.InvokeAsync(() => picked.ChangeAsync(new ChangeEventArgs { Value = picked.GetAttribute("value") }));
        var end = page.FindAll(".rz-invite option").Single(option => option.TextContent.Trim() == days).GetAttribute("value");
        await page.InvokeAsync(() => page.Find(".rz-invite select").ChangeAsync(new ChangeEventArgs { Value = end }));
    }

    private async Task SaveTheChannelAsync(IRenderedFragment page, string typed)
    {
        await page.InvokeAsync(() => page.Find("#rz-manage input[type=text]").ChangeAsync(new ChangeEventArgs { Value = typed }));
        await PressAsync(page, "#rz-manage .rz-pair > .piu-btn");
    }
}
