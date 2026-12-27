using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class PlayersInsideTests : ToolPageTestBase
{
    private const int Pooled = 1113;
    private const int Direct = 3;

    private static readonly Guid Old = Guid.Parse("7c0e1d52-4021-4b8a-9c1f-5d6e7f8a9b31");
    private static readonly Guid Young = Guid.Parse("7c0e1d52-4022-4b8a-9c1f-5d6e7f8a9b32");
    private static readonly DateTimeOffset ALateEvening = new(2026, 10, 8, 23, 30, 0, TimeSpan.Zero);
    private static readonly string Here = $"{Address}/players";

    private readonly List<IBaseRequest> _sent = new();

    private static MadeUpTool WithTwoLinks() => new MadeUpTool().WithLink(Young, made: ALateEvening.AddMonths(2)).WithLink(Old, "posted in the club chat", ALateEvening);

    private IRenderedComponent<ConsolePlayers> OpenPlayers(MadeUpTool tool, string? address = null, int pooled = Pooled)
    {
        ThereIs(tool);
        Hear<CreateToolInviteLinkCommand, Guid>(_ => tool.WithLink(Young, made: Now), Young);
        Hear<RevokeToolInviteLinkCommand>(sent => tool.WithoutLink(sent.Code));
        Hear<SetToolInviteLinkNoteCommand>(sent => tool.WithLink(sent.Code, sent.Note is { Length: > 0 } note ? note : null, ALateEvening));
        Hear<SetToolAllToolsShareCommand>(sent => tool.With(t => t with { AcceptsAllToolsShare = sent.Accepts, ConnectedPlayers = sent.Accepts ? pooled + Direct : Direct }));
        return Open<ConsolePlayers>(address ?? Here);
    }

    private void Hear<TCommand>(Func<TCommand, MadeUpTool> does) where TCommand : IRequest =>
        Mediator.Setup(m => m.Send(It.IsAny<TCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest sent, CancellationToken _) => Take((TCommand)sent, does));

    private void Hear<TCommand, TAnswer>(Func<TCommand, MadeUpTool> does, TAnswer answer) where TCommand : IRequest<TAnswer> =>
        Mediator.Setup(m => m.Send(It.IsAny<TCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest<TAnswer> sent, CancellationToken _) => Take((TCommand)sent, does)).ReturnsAsync(answer);

    private void Take<TCommand>(TCommand sent, Func<TCommand, MadeUpTool> does) where TCommand : IBaseRequest
    {
        _sent.Add(sent);
        ThereIs(does(sent));
    }

    private static IElement Press(IRenderedFragment page, string words) => page.FindAll(".shows button").First(button => button.TextContent.Trim() == words);

    private static string Accepting(IRenderedFragment page) => page.Find(".piu-setting").GetAttribute("data-saved")!;

    private static Task SwitchAsync(IRenderedFragment page, bool on) => page.Find(".piu-setting input").ChangeAsync(new ChangeEventArgs { Value = on });

    [Fact]
    [Trait("Verifies", "CONSOLE-022")]
    public void EveryLinkShowsItsAddressItsDayAndItsNoteOldestFirst()
    {
        var page = OpenPlayers(WithTwoLinks());

        Assert.Equal(new[] { $"localhost/CommunityTools/Invite/{Old}", $"localhost/CommunityTools/Invite/{Young}" }, Texts(page, ".tp-link code"));
        Assert.Equal(new[] { $"http://localhost/CommunityTools/Invite/{Old}", $"http://localhost/CommunityTools/Invite/{Young}" }, page.FindAll("[data-copy]").Select(copy => copy.GetAttribute("data-copy")));
        Assert.Equal(new[] { "2026-10-08T23:30:00Z", "2026-12-08T23:30:00Z" }, page.FindAll(".tp-link time").Select(time => time.GetAttribute("datetime")));
        Assert.Equal(new[] { "posted in the club chat", "" }, page.FindAll(".tp-link input").Select(note => note.GetAttribute("value") ?? ""));
        Assert.Equal(new[] { "Where you shared it optional", "Where you shared it optional" }, Texts(page, ".tp-link label"));
        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-022")]
    public async Task ANewLinkIsAddedAndGetsTheFocus()
    {
        var page = OpenPlayers(new MadeUpTool());
        Assert.Equal("No link yet. Make one and send it to a player: they see what your tool is and what it would read, and decide.", Text(page, ".tp-none"));

        await Press(page, "New invite link").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { new CreateToolInviteLinkCommand(Id) }, _sent);
        Assert.Equal(new[] { $"localhost/CommunityTools/Invite/{Young}" }, Texts(page, ".tp-link code"));
        Assert.Empty(page.FindAll(".tp-none"));
        Assert.Equal("1 open", Text(page, "[data-strand=links] .now"));
        Assert.Single(JSInterop.Invocations["Blazor._internal.domWrapper.focus"]);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-022")]
    [InlineData(" on the forum ", "on the forum")]
    [InlineData("  ", "")]
    public async Task ANoteIsSavedWhenItsBoxIsLeft(string typed, string saved)
    {
        var page = OpenPlayers(WithTwoLinks());

        await page.Find(".tp-link input").ChangeAsync(new ChangeEventArgs { Value = typed });
        Assert.Empty(_sent);
        await page.Find(".tp-link .piu-field").TriggerEventAsync("onfocusout", new FocusEventArgs());

        Assert.Equal(new[] { new SetToolInviteLinkNoteCommand(Id, Old, saved) }, _sent);
        Assert.Equal(new[] { "Saved", "" }, Texts(page, ".tp-link .said"));
        await page.Find(".tp-link .piu-field").TriggerEventAsync("onfocusout", new FocusEventArgs());
        Assert.Single(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-022")]
    public async Task ANoteThatIsTooLongIsNotSent()
    {
        var page = OpenPlayers(WithTwoLinks());

        await page.Find(".tp-link input").ChangeAsync(new ChangeEventArgs { Value = new string('a', 201) });
        await page.Find(".tp-link .piu-field").TriggerEventAsync("onfocusout", new FocusEventArgs());

        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-022")]
    public async Task ANoteThatIsNotSavedSaysSoAndStaysInItsBox()
    {
        var page = OpenPlayers(WithTwoLinks());
        Mediator.Setup(m => m.Send(It.IsAny<SetToolInviteLinkNoteCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("No server"));

        await page.Find(".tp-link input").ChangeAsync(new ChangeEventArgs { Value = "on the forum" });
        await page.Find(".tp-link .piu-field").TriggerEventAsync("onfocusout", new FocusEventArgs());

        Assert.Equal("That didn’t work.", Assert.Single(JSInterop.Messages()).Words);
        Assert.Equal(("on the forum", ""), (page.Find(".tp-link input").GetAttribute("value"), Text(page, ".tp-link .said")));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-022")]
    public async Task RevokeAsksByTheNoteOrTheDayAndOnlyThenDoesIt()
    {
        Script.Setup<string?>("start", _ => true).SetResult("Asia/Seoul");
        var page = OpenPlayers(WithTwoLinks().WithLink(Young, made: ALateEvening));
        Assert.Equal(new[] { "Revoke the link “posted in the club chat”?", "Revoke the link made 9 October 2026?" }, Texts(page, ".tp-link .ask .words > b:first-child"));
        Assert.Equal("Whoever still has it sees that it doesn’t work. Players who came in by it stay connected.", Text(page, ".tp-link .ask small"));
        Assert.Equal("Keep it", Text(page, ".tp-link [data-no]"));

        Assert.Empty(_sent);
        var first = page.Find(".tp-link code").TextContent[^36..];
        await page.Find(".tp-link [data-yes]").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { new RevokeToolInviteLinkCommand(Id, Guid.Parse(first)) }, _sent);
        Assert.DoesNotContain(first, page.Markup);
        Assert.Single(page.FindAll(".tp-link"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-022")]
    [Trait("Verifies", "CONSOLE-013")]
    [InlineData(true, 1)]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void LinksThatWaitForDiscordSaySo(bool isMine, int links)
    {
        if (!isMine) SignedInAs(Owner.Id, "Owner");

        var page = OpenPlayers(new MadeUpTool().WithoutDiscord().WithLinks(links));

        Assert.Equal(links == 0 ? [] : ["Nobody can connect through these links yet."], Texts(page, ".tp-ways .piu-notice b"));
        Assert.Equal(isMine && links > 0 ? [$"/Login/Discord/Link?returnUrl={Uri.EscapeDataString(Here)}"] : [], page.FindAll(".tp-ways [data-discord]").Select(link => link.GetAttribute("href")!));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-023")]
    [InlineData(true, 1116, "Connected 1,116 players, and you You are connected to your own tool, so you always have one real player to build against.")]
    [InlineData(true, 1, "Connected 1 player, and you You are connected to your own tool, so you always have one real player to build against.")]
    [InlineData(false, 1116, "Connected 1,116 players")]
    public void ConnectedLeavesOutTheMaker(bool isMine, int players, string says)
    {
        if (!isMine) SignedInAs(Owner.Id, "Owner");

        var page = OpenPlayers(new MadeUpTool().With(t => t with { ConnectedPlayers = players }));

        Assert.Equal(says, string.Join(" ", Texts(page, ".tp-fact > *")));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-026")]
    [Trait("Verifies", "SHARE-005")]
    [InlineData(1113, "It can’t read 1,113 players who share with all tools any more")]
    [InlineData(1, "It can’t read 1 player who shares with all tools any more")]
    public async Task TheSwitchSavesAtOnceSaysWhomItLosesAndUndoBringsThemBack(int pooled, string says)
    {
        var page = OpenPlayers(new MadeUpTool().With(t => t with { ConnectedPlayers = pooled + Direct }), pooled: pooled);
        Assert.True(page.Find(".piu-setting input").HasAttribute("checked"));

        await SwitchAsync(page, false);

        Assert.Equal(new[] { new SetToolAllToolsShareCommand(Id, false) }, _sent);
        Assert.Equal(("saved", "3 players, and you", "Off"), (Accepting(page), Text(page, ".tp-fact > p"), Text(page, "[data-strand=all] .now")));
        var said = Assert.Single(JSInterop.Messages());
        Assert.Equal((says, "Undo"), (said.Words, said.Label));

        await JSInterop.PressInAMessage(page, "PutBack", said.Act);

        Assert.Equal(new[] { new SetToolAllToolsShareCommand(Id, false), new SetToolAllToolsShareCommand(Id, true) }, _sent);
        Assert.Equal(("They’re back", "On"), (JSInterop.Messages()[^1].Words, Text(page, "[data-strand=all] .now")));
        Assert.True(page.Find(".piu-setting input").HasAttribute("checked"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-026")]
    public async Task SwitchedOnAgainByHandTheMessageGoesAndNothingNewIsSaid()
    {
        var page = OpenPlayers(new MadeUpTool());

        await SwitchAsync(page, false);
        await SwitchAsync(page, true);

        Assert.Single(JSInterop.Messages());
        Assert.Single(JSInterop.Invocations["PIU.untoast"]);
        Assert.Equal("On", Text(page, "[data-strand=all] .now"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-026")]
    public async Task SwitchedOnAgainWhileTheFirstPressIsStillSavedTheMessageGoesOnceItIsOn()
    {
        var page = OpenPlayers(new MadeUpTool());
        var saves = new TaskCompletionSource();
        Mediator.Setup(m => m.Send(It.Is<SetToolAllToolsShareCommand>(sent => !sent.Accepts), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await saves.Task;
                ThereIs(new MadeUpTool().With(t => t with { AcceptsAllToolsShare = false, ConnectedPlayers = Direct }));
            });

        await SwitchAsync(page, false);
        await SwitchAsync(page, true);
        Assert.Empty(JSInterop.Messages());
        saves.SetResult();

        page.WaitForAssertion(() => Assert.Equal([JSInterop.Messages().Single().Act], JSInterop.Invocations["PIU.untoast"].Select(call => (int)call.Arguments[0]!)));
        Assert.Equal(("saved", "On"), (Accepting(page), Text(page, "[data-strand=all] .now")));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-026")]
    public async Task SwitchedOnAgainAfterALookAtAnotherLineTheMessageGoesToo()
    {
        var page = OpenPlayers(new MadeUpTool());
        await SwitchAsync(page, false);
        var tool = page.FindComponent<ToolPage>();

        await page.InvokeAsync(() => tool.Instance.Turn($"http://localhost{Address}/insights"));
        Assert.Empty(page.FindAll(".piu-setting"));
        await page.InvokeAsync(() => tool.Instance.Turn($"http://localhost{Here}"));
        await SwitchAsync(page, true);

        Assert.Equal([JSInterop.Messages().Single().Act], JSInterop.Invocations["PIU.untoast"].Select(call => (int)call.Arguments[0]!));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-026")]
    public async Task ASwitchThatDoesNotGetThroughGoesBackAndSaysSo()
    {
        var page = OpenPlayers(new MadeUpTool());
        Mediator.Setup(m => m.Send(It.IsAny<SetToolAllToolsShareCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("No server"));

        await SwitchAsync(page, false);

        Assert.Equal(("failed", "On"), (Accepting(page), Text(page, "[data-strand=all] .now")));
        Assert.True(page.Find(".piu-setting input").HasAttribute("checked"));
        Assert.Empty(JSInterop.Messages());
        Assert.DoesNotContain("No server", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-026")]
    public void AToolThatWantsTheSessionHasNoSwitch()
    {
        var page = OpenPlayers(new MadeUpTool().Sending(WebhookMode.PiuGameSession));

        Assert.Empty(page.FindAll(".piu-setting"));
        Assert.Equal("Never reaches a tool that asks for the PIUGame session. Every player has to agree to that one by one.", Text(page, ".tp-fact > p"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-011")]
    [InlineData("/players", null, "links")]
    [InlineData("/players#all", "all", "all")]
    public void BothLinesOpenTheSamePartAndTheOnePressedComesFirst(string section, string? first, string line)
    {
        var page = OpenPlayers(new MadeUpTool(), Address + section);

        Assert.Equal((first, line), (page.Find(".tp-split").GetAttribute("data-first"), page.Find(".strand[aria-current]").GetAttribute("data-strand")));
        Assert.Equal("How players come in", Text(page, ".shows .piu-h2"));
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhileTheToggleIsOffPlayersIsTheSectionOfToday(FeatureState state)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { WithTwoLinks().Page().Tool });
        Mediator.Setup(m => m.Send(It.IsAny<GetToolInviteLinksQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(WithTwoLinks().Page().InviteLinks);

        var page = OpenPlayers(WithTwoLinks());

        Assert.Empty(page.FindAll(".ct-page"));
        Assert.Equal(new[] { Old.ToString(), Young.ToString() }, Texts(page, ".ct-secret pre"));
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
