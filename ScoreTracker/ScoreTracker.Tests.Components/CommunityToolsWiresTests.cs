using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityToolsWiresTests : ComponentTestBase
{
    private static readonly DateTimeOffset AMonthAgo = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    private readonly List<ToolOnMyPage> _tools = [];
    private readonly HashSet<Guid> _connected = [];
    private readonly HashSet<Guid> _blocked = [];
    private readonly HashSet<Guid> _onlyDirect = [];
    private readonly List<string> _sent = [];
    private readonly List<Guid> _clicks = [];

    private bool _shares = true;
    private int _readings;
    private int _madeByMe;
    private int _waiting;
    private Func<string, Exception?> _refuses = _ => null;
    private TaskCompletionSource? _answers;
    private TaskCompletionSource? _isRead;
    private User _me = new(Guid.Parse("4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75"), Name.From("NIGHTJAR"), true, null, new Uri("https://example.invalid/nightjar.png"), null);

    public CommunityToolsWiresTests()
    {
        this.RenderInteractive();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(() => _me);
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Toggles.Set(FeatureToggle.CommunityToolsPages, FeatureState.Live);

        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityToolsQuery>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            _readings++;
            var answer = new MyCommunityTools(_shares, _tools.Where(Reads).Select(tool => tool with { ConnectedAt = _connected.Contains(tool.Id) ? AMonthAgo : null, Players = null }).ToArray(),
                _tools.Where(tool => tool.Listing != null && !Reads(tool)).OrderByDescending(tool => tool.Players).ToArray(), _madeByMe, _waiting);
            if (_isRead is { } isRead) await isRead.Task;
            return answer;
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetShareWithAllToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _shares);
        Mediator.Setup(m => m.Send(It.IsAny<ConnectToolCommand>(), It.IsAny<CancellationToken>()))
            .Returns((ConnectToolCommand sent, CancellationToken _) => Hear(sent.AcceptedSessionSharing ? "Connect with the session" : "Connect", sent.ToolId, () =>
            {
                _connected.Add(sent.ToolId);
                _blocked.Remove(sent.ToolId);
            }));
        Mediator.Setup(m => m.Send(It.IsAny<DisconnectToolCommand>(), It.IsAny<CancellationToken>()))
            .Returns((DisconnectToolCommand sent, CancellationToken _) => Hear("Disconnect", sent.ToolId, () => _connected.Remove(sent.ToolId)));
        Mediator.Setup(m => m.Send(It.IsAny<BlockToolCommand>(), It.IsAny<CancellationToken>()))
            .Returns((BlockToolCommand sent, CancellationToken _) => Hear("Block", sent.ToolId, () =>
            {
                _connected.Remove(sent.ToolId);
                _blocked.Add(sent.ToolId);
            }));
        Mediator.Setup(m => m.Send(It.IsAny<UnblockToolCommand>(), It.IsAny<CancellationToken>()))
            .Returns((UnblockToolCommand sent, CancellationToken _) => Hear("Unblock", sent.ToolId, () => _blocked.Remove(sent.ToolId)));
        Mediator.Setup(m => m.Send(It.IsAny<SetShareWithAllToolsCommand>(), It.IsAny<CancellationToken>()))
            .Returns((SetShareWithAllToolsCommand sent, CancellationToken _) => Hear($"Share {sent.Share}", null, () => _shares = sent.Share));
        Mediator.Setup(m => m.Send(It.IsAny<RecordToolClickCommand>(), It.IsAny<CancellationToken>()))
            .Returns((RecordToolClickCommand sent, CancellationToken _) =>
            {
                _clicks.Add(sent.ToolId);
                return Task.CompletedTask;
            });
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolConnectionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PlayerToolConnectionRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPublicToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PublicToolRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ToolRecord>());
    }

    private MessageOnThePage[] Messages => MessagesOnThePage.Messages(this);

    private string Location => Services.GetRequiredService<NavigationManager>().Uri;

    private bool Reads(ToolOnMyPage tool) => !tool.IsMine && (_connected.Contains(tool.Id) || (_shares && !_blocked.Contains(tool.Id) && !_onlyDirect.Contains(tool.Id) && !tool.RequiresPiuGameSession));

    private Task Hear(string what, Guid? tool, Action does)
    {
        var said = tool == null ? what : $"{what} {_tools.Single(each => each.Id == tool).Name}";
        _sent.Add(said);
        return AnswerAsync();

        async Task AnswerAsync()
        {
            if (_answers is { } answers) await answers.Task;
            if (_refuses(said) is { } refusal) throw refusal;
            does();
        }
    }

    private ToolOnMyPage Add(string name, string maker = "KAIJU7", bool isListed = false, bool isConnected = false, bool isSession = false, bool isOnlyDirect = false, bool isMine = false, int players = 0, ToolKind kind = ToolKind.Integrated)
    {
        var tool = new ToolOnMyPage(Guid.NewGuid(), name, maker, isSession, isListed ? new ToolListing(kind, $"What {name} does", "https://tool.example/", "https://github.com/example/tool") : null) { IsMine = isMine, Players = players };
        _tools.Add(tool);
        if (isConnected) _connected.Add(tool.Id);
        if (isOnlyDirect || kind == ToolKind.ListingOnly) _onlyDirect.Add(tool.Id);
        return tool;
    }

    private IRenderedFragment Open() => Render(builder =>
    {
        builder.OpenComponent<MudBlazor.MudDialogProvider>(0);
        builder.CloseComponent();
        builder.OpenComponent<CommunityToolsDirectory>(1);
        builder.CloseComponent();
    });

    private static IElement RowOf(IRenderedFragment page, string tool) => page.FindAll("li.piu-listrow").Single(row => row.QuerySelector(".title")!.TextContent.StartsWith($"{tool} by", StringComparison.Ordinal));

    private static string[] RowsUnder(IRenderedFragment page, string title) => page.FindAll(".piu-panel").Where(panel => panel.QuerySelector("h2")!.TextContent == title)
        .SelectMany(panel => panel.QuerySelectorAll("li.piu-listrow .title").Select(name => name.FirstChild!.TextContent.Trim())).ToArray();

    private static IElement SwitchOf(IRenderedFragment page, string tool) => RowOf(page, tool).QuerySelector("input[role=switch]")!;

    private static bool IsOn(IRenderedFragment page, string tool) => SwitchOf(page, tool).HasAttribute("data-on");

    private static Task Switch(IRenderedFragment page, string tool, bool on) => SwitchOf(page, tool).ChangeAsync(new ChangeEventArgs { Value = on });

    private static Task Pull(IRenderedFragment page, bool on, params ToolOnMyPage[] tools) =>
        page.Find(".piu-lineboard .ends").TriggerEventAsync("onswitched", new SwitchedEventArgs { Ids = tools.Select(tool => tool.Id.ToString()).ToArray(), On = on, Number = 1 });

    private static Task Press(IElement button) => button.ClickAsync(new MouseEventArgs());

    private static IElement ButtonIn(IElement around, string words) => around.QuerySelectorAll("button, a").Single(button => button.TextContent.Trim() == words);

    private Task PressInAMessage(IRenderedFragment page, string does, params int[] acts) => MessagesOnThePage.PressInAMessage(this, page, does, acts);

    private static string NoteOf(IRenderedFragment page, string tool) => RowOf(page, tool).QuerySelector(".note")?.TextContent.Trim() ?? "";

    private static string Hub(IRenderedFragment page) => page.Find("[data-start=own] .say p").TextContent.Trim();

    [Theory]
    [InlineData(FeatureState.Dark, false, false)]
    [InlineData(FeatureState.Dark, true, false)]
    [InlineData(FeatureState.SemiDark, false, false)]
    [InlineData(FeatureState.SemiDark, true, true)]
    [InlineData(FeatureState.Live, false, true)]
    public void TheToggleDecidesWhichPageStandsAtTheAddress(FeatureState state, bool isOwner, bool isNew)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        if (isOwner) _me = Owner;
        Add("Set Planner");

        var page = Open();

        Assert.Equal(isNew ? 1 : 0, page.FindAll(".ct-page").Count);
        Assert.Equal(isNew ? 0 : 1, page.FindAll(".ct-dir-strip").Count);
        var asked = Mediator.Invocations.Select(call => call.Arguments[0].GetType().Name).ToArray();
        Assert.Equal(isNew ? ["GetMyCommunityToolsQuery"] : ["GetMyToolConnectionsQuery", "GetPublicToolsQuery", "GetMyToolsQuery"], asked);
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.Live)]
    [Trait("Verifies", "TOOLDIR-001")]
    public void SignedOutEitherPageGoesStraightToSignInAndBack(FeatureState state)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        Open();

        Assert.Equal("http://localhost/Login?returnUrl=%2FCommunityTools", Location);
        Assert.Empty(Mediator.Invocations);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-003")]
    public void ItSaysNothingOfTheKindBeforeItKnowsAndShowsAGreyShapeUntilThen()
    {
        var answer = new TaskCompletionSource<MyCommunityTools>();
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityToolsQuery>(), It.IsAny<CancellationToken>())).Returns(answer.Task);

        var page = Open();

        Assert.NotEmpty(page.FindAll("[aria-busy=true] .piu-skel"));
        Assert.DoesNotContain("read your scores", page.Find(".ct-page").TextContent);
        answer.SetResult(new MyCommunityTools(false, [], [], 0, 0));
        page.WaitForAssertion(() => Assert.Equal("No tools can read your scores", Hub(page)));
        Assert.Empty(page.FindAll(".piu-skel"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-003")]
    [Trait("Verifies", "SHARE-007")]
    public void TheOnesYouConnectedComeFirstThenThoseThroughTheSwitchListedOnesBeforeTheOthers()
    {
        Add("warmup-test");
        Add("Set Planner");
        Add("Folder Counter", isListed: true);
        Add("Step Stats", isListed: true, isConnected: true);
        Add("Combo Coach", isConnected: true);
        Add("Step Ledger", isListed: true, isConnected: true, isSession: true);

        var page = Open();

        Assert.Equal("6 tools can read your scores", Hub(page));
        Assert.Equal(["Combo Coach", "Step Ledger", "Step Stats"], RowsUnder(page, "You connected"));
        Assert.Equal(["Folder Counter", "Set Planner", "warmup-test"], RowsUnder(page, "Through sharing with all tools"));
        Assert.Equal(("careful", "own"), Line("Step Ledger"));
        Assert.Equal(("picked", "own"), Line("Step Stats"));
        Assert.Equal(("shared", "all"), Line("Set Planner"));
        Assert.Contains("3 tools read your scores through this one switch. A public profile turns it on.", page.Find("[data-start=all] .note").TextContent);
        return;

        (string?, string?) Line(string tool) => (RowOf(page, tool).QuerySelector(".piu-lineend")!.GetAttribute("data-wire"), RowOf(page, tool).QuerySelector(".piu-lineend")!.GetAttribute("data-from"));
    }

    [Theory]
    [InlineData(1, "1 tool can read your scores")]
    [InlineData(2, "2 tools can read your scores")]
    [Trait("Verifies", "TOOLDIR-003")]
    public void TheNumberIsInWordsForOneAndForMore(int tools, string says)
    {
        for (var i = 0; i < tools; i++) Add($"Tool {i}");

        Assert.Equal(says, Hub(Open()));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-003")]
    public async Task OfElevenThroughTheSwitchTheFirstEightAreThereAndTheRestOnAPress()
    {
        for (var i = 0; i < 11; i++) Add($"Tool {i:00}");
        var page = Open();
        Assert.Equal(8, RowsUnder(page, "Through sharing with all tools").Length);
        Assert.Equal(("shared", true), (page.Find("[data-end=rest]").GetAttribute("data-wire"), page.Find("[data-end=rest]").HasAttribute("data-several")));

        await Press(ButtonIn(page.Find(".ct-rest"), "and 3 more"));

        Assert.Equal(11, RowsUnder(page, "Through sharing with all tools").Length);
        Assert.Empty(page.FindAll(".ct-rest"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-003")]
    public void TenAreAllThere()
    {
        for (var i = 0; i < 10; i++) Add($"Tool {i:00}");

        Assert.Equal(10, RowsUnder(Open(), "Through sharing with all tools").Length);
    }

    [Theory]
    [InlineData(false, false, "No tools are listed yet. Build the first one, or connect to a private tool with an invite link.")]
    [InlineData(true, true, "Every listed tool reads your scores already.")]
    [Trait("Verifies", "TOOLDIR-004")]
    public void WithNoneLeftItSaysWhy(bool isListed, bool isConnected, string says)
    {
        Add("Step Ledger", isListed: isListed, isConnected: isConnected);

        Assert.Equal(says, Open().Find(".ct-none").TextContent);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task ARowStaysWhenItsToolIsSwitchedOffAndUndoPutsBackExactlyWhatWasThere()
    {
        Add("Combo Coach");
        Add("Set Planner");
        Add("Step Stats");
        var page = Open();

        await Switch(page, "Set Planner", false);

        Assert.Equal(["Block Set Planner"], _sent);
        Assert.Equal(["Combo Coach", "Set Planner", "Step Stats"], RowsUnder(page, "Through sharing with all tools"));
        Assert.Equal((false, "Blocked by you just now", "2 tools can read your scores"), (IsOn(page, "Set Planner"), NoteOf(page, "Set Planner"), Hub(page)));
        Assert.Equal(("Set Planner can no longer read your scores", "Undo", 2), (Messages[^1].Words, Messages[^1].Label, _readings));

        await PressInAMessage(page, "PutBack", Messages[^1].Act);

        Assert.Equal(["Block Set Planner", "Unblock Set Planner"], _sent);
        Assert.Equal((true, "", "3 tools can read your scores"), (IsOn(page, "Set Planner"), NoteOf(page, "Set Planner"), Hub(page)));
        Assert.Empty(_connected);
        Assert.Empty(_blocked);
        Assert.Equal("Put back", Messages[^1].Words);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task AToolConnectedDirectlyThatCameThroughTheSwitchTooIsOffAfterOnePress()
    {
        var coach = Add("Combo Coach", isListed: true, isConnected: true);
        Add("Step Stats", isListed: true, isConnected: true, isOnlyDirect: true);
        var page = Open();

        await Switch(page, "Combo Coach", false);

        Assert.Equal(["Block Combo Coach"], _sent);
        Assert.False(Reads(coach));
        Assert.Equal(["Combo Coach", "Step Stats"], RowsUnder(page, "You connected"));
        Assert.Equal("Disconnected just now", NoteOf(page, "Combo Coach"));
        Assert.Null(RowOf(page, "Combo Coach").QuerySelector("input[role=switch]"));
        await PressInAMessage(page, "PutBack", Messages[^1].Act);

        Assert.Equal(["Block Combo Coach", "Connect Combo Coach"], _sent);
        Assert.True(_connected.SetEquals(_tools.Select(tool => tool.Id)));
        Assert.Empty(_blocked);
        Assert.True(IsOn(page, "Combo Coach"));
    }

    [Theory]
    [Trait("Verifies", "TOOLDIR-011")]
    [InlineData(true, false, "Block Step Stats")]
    [InlineData(true, true, "Block Step Stats")]
    [InlineData(false, false, "Disconnect Step Stats")]
    [InlineData(false, true, "Disconnect Step Stats")]
    public async Task OneThatOnlyYourOwnConnectionReachedIsBlockedTooWhileYouShareWithAllTools(bool shares, bool isSession, string sent)
    {
        _shares = shares;
        var tool = Add("Step Stats", isListed: true, isConnected: true, isOnlyDirect: true, isSession: isSession);
        var page = Open();

        await Switch(page, "Step Stats", false);

        Assert.Equal([sent], _sent);
        _onlyDirect.Remove(tool.Id);
        Assert.False(Reads(tool));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task SharingTurnedOnElsewhereMeanwhileCountsToo()
    {
        _shares = false;
        Add("Step Stats", isConnected: true, isOnlyDirect: true);
        var page = Open();
        _shares = true;

        await Switch(page, "Step Stats", false);

        Assert.Equal(["Disconnect Step Stats", "Block Step Stats"], _sent);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task APullOverThreeIsOneMessageOneUndoAndOneNewReading()
    {
        var pulled = new[] { Add("Combo Coach"), Add("Set Planner"), Add("Step Stats") };
        Add("Stamina Notes");
        var page = Open();

        await Pull(page, false, pulled);

        Assert.Equal(["Block Combo Coach", "Block Set Planner", "Block Step Stats"], _sent);
        Assert.Equal(2, _readings);
        var said = Assert.Single(Messages);
        Assert.Equal(("3 tools can no longer read your scores", "Undo"), (said.Words, said.Label));
        Assert.Equal("1 tool can read your scores", Hub(page));

        await PressInAMessage(page, "PutBack", said.Act);

        Assert.Equal(("4 tools can read your scores", 3), (Hub(page), _readings));
        Assert.Equal("All 3 are back", Messages[^1].Words);
        Assert.Empty(_connected);
        Assert.Empty(_blocked);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task EveryToolOfAPullAndOfItsUndoIsOnItsWayBeforeTheFirstIsAnswered()
    {
        var pulled = new[] { Add("Combo Coach"), Add("Set Planner"), Add("Step Stats", isConnected: true, isOnlyDirect: true) };
        var page = Open();
        _answers = new TaskCompletionSource();

        var off = Pull(page, false, pulled);
        Assert.Equal(["Block Combo Coach", "Block Set Planner", "Block Step Stats"], _sent);
        _answers.SetResult();
        await off;

        _answers = new TaskCompletionSource();
        var back = PressInAMessage(page, "PutBack", Messages[^1].Act);
        Assert.Equal(["Unblock Combo Coach", "Unblock Set Planner", "Connect Step Stats"], _sent.Skip(3));
        _answers.SetResult();
        await back;
        Assert.Equal("3 tools can read your scores", Hub(page));
    }

    [Theory]
    [Trait("Verifies", "TOOLDIR-011")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task APageThatIsLeftBeforeTheFirstIsAnsweredStopsNoneOfThem(bool isTheUndo)
    {
        var pulled = new[] { Add("Combo Coach"), Add("Set Planner"), Add("Step Stats") };
        var page = Open();
        if (isTheUndo) await Pull(page, false, pulled);
        Mediator.Invocations.Clear();
        _answers = new TaskCompletionSource();

        var press = isTheUndo ? PressInAMessage(page, "PutBack", Messages[^1].Act) : Pull(page, false, pulled);
        DisposeComponents();
        _answers.SetResult();
        await press;

        var sent = Mediator.Invocations.Where(call => call.Arguments[0] is BlockToolCommand or UnblockToolCommand).ToArray();
        Assert.Equal(3, sent.Length);
        Assert.All(sent, call => Assert.False(((CancellationToken)call.Arguments[1]).CanBeCanceled));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    [Trait("Verifies", "TOOLDIR-018")]
    public async Task ThePressesAfterTheFirstAreSentWhileThePageIsStillReadAgainAndNothingJumpsBackMeanwhile()
    {
        foreach (var name in new[] { "Combo Coach", "Set Planner", "Step Stats" }) Add(name);
        var page = Open();
        var first = _isRead = new TaskCompletionSource();

        await Switch(page, "Combo Coach", false);
        await Switch(page, "Set Planner", false);
        Assert.Equal(["Block Combo Coach", "Block Set Planner"], _sent);
        var second = _isRead = new TaskCompletionSource();
        first.SetResult();
        page.WaitForAssertion(() => Assert.Equal(4, _readings));
        Assert.Equal((false, false, true), (IsOn(page, "Combo Coach"), IsOn(page, "Set Planner"), IsOn(page, "Step Stats")));
        await page.Find("[data-start=all] input[role=switch]").ChangeAsync(new ChangeEventArgs { Value = false });
        Assert.Equal("Share False", _sent[^1]);

        _isRead = null;
        second.SetResult();
        page.WaitForAssertion(() => Assert.Equal("No tools can read your scores", Hub(page)));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task OffOnAndOffAgainIsSentThoughThePageStillSaysOffFromTheFirstTime()
    {
        Add("Combo Coach");
        Add("Set Planner");
        var page = Open();
        await Switch(page, "Set Planner", false);
        _isRead = new TaskCompletionSource();

        await Switch(page, "Set Planner", true);
        Assert.Equal(["Combo Coach", "Set Planner"], RowsUnder(page, "Through sharing with all tools"));
        await Switch(page, "Set Planner", false);

        Assert.Equal(["Block Set Planner", "Unblock Set Planner", "Block Set Planner"], _sent);
        _isRead.SetResult();
        page.WaitForAssertion(() => Assert.Equal(("1 tool can read your scores", false), (Hub(page), IsOn(page, "Set Planner"))));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task UndoOfThreePutsTwoBackWhenTheFirstOneIsGone()
    {
        var pulled = new[] { Add("Combo Coach"), Add("Set Planner"), Add("Step Stats") };
        var page = Open();
        await Pull(page, false, pulled);
        _refuses = said => said.EndsWith("Combo Coach", StringComparison.Ordinal) ? new TimeoutException() : null;

        await PressInAMessage(page, "PutBack", Messages[^1].Act);

        Assert.Equal((false, true, true), (IsOn(page, "Combo Coach"), IsOn(page, "Set Planner"), IsOn(page, "Step Stats")));
        Assert.Equal(("Couldn’t put it back.", "Try again"), (Messages[^1].Words, Messages[^1].Label));
        _sent.Clear();
        await PressInAMessage(page, "TryAgain", Messages[^1].Act);
        Assert.Equal(["Unblock Combo Coach"], _sent);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task OneAfterTheOtherSharesTheMessageToo()
    {
        var two = new[] { Add("Combo Coach"), Add("Set Planner") };
        Add("Step Stats", isConnected: true, isOnlyDirect: true);
        var page = Open();

        await Pull(page, false, two);
        await Switch(page, "Step Stats", false);

        Assert.Single(Messages.Select(said => said.Group).Distinct());
        Assert.Equal(["3 tools can no longer read your scores"], Messages[^1].Counts);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task ASwitchTurnedOnAgainLiftsTheBlockAndTakesTheMessageAway()
    {
        var tool = Add("Set Planner");
        var page = Open();
        await Switch(page, "Set Planner", false);

        await Switch(page, "Set Planner", true);

        Assert.Equal(["Block Set Planner", "Unblock Set Planner"], _sent);
        Assert.True(IsOn(page, "Set Planner"));
        Assert.Equal([Messages[^1].Act], JSInterop.Invocations["PIU.untoast"].Select(call => (int)call.Arguments[0]!));
        await PressInAMessage(page, "PutBack", Messages[^1].Act);
        Assert.Equal(2, _sent.Count);
        Assert.True(Reads(tool));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task AnUndoThatDidNotGetThroughCanBeTriedAgain()
    {
        Add("Set Planner");
        var page = Open();
        await Switch(page, "Set Planner", false);
        _refuses = said => said == "Unblock Set Planner" ? new TimeoutException() : null;

        await PressInAMessage(page, "PutBack", Messages[^1].Act);
        Assert.False(IsOn(page, "Set Planner"));
        Assert.Equal(("Couldn’t put it back.", "Try again"), (Messages[^1].Words, Messages[^1].Label));
        _refuses = _ => null;
        await PressInAMessage(page, "TryAgain", Messages[^1].Act);

        Assert.Empty(_connected);
        Assert.True(IsOn(page, "Set Planner"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task ASessionToolSwitchedOffHasNoUndoAndItsMessageSpeaksOfTheKey()
    {
        Add("Step Ledger", isListed: true, isConnected: true, isSession: true);
        var page = Open();

        await Switch(page, "Step Ledger", false);

        Assert.Equal(("Step Ledger can no longer read your scores. A PIUGame key it already has works until piugame.com expires it.", null), (Messages[^1].Words, Messages[^1].Label));
        Assert.Equal("Disconnected just now. A PIUGame key it already has works until piugame.com expires it.", NoteOf(page, "Step Ledger"));
        Assert.Empty(page.FindAll(".ct-none"));
        Assert.Empty(RowsUnder(page, "More tools"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-018")]
    [Trait("Verifies", "SHARE-002")]
    public async Task TurningTheSwitchOffKeepsTheRowsEachWithConnect()
    {
        Add("Combo Coach");
        Add("Step Stats", isListed: true);
        Add("Folder Counter", isConnected: true);
        var page = Open();

        await page.Find("[data-start=all] input[role=switch]").ChangeAsync(new ChangeEventArgs { Value = false });

        Assert.Equal(["Share False"], _sent);
        Assert.Equal(["Step Stats", "Combo Coach"], RowsUnder(page, "Until you turned sharing off"));
        Assert.Equal("1 tool can read your scores", Hub(page));
        Assert.Contains("Off: only tools you connect yourself can read your scores.", page.Find("[data-start=all] .note").TextContent);
        await Press(RowOf(page, "Combo Coach").QuerySelector("[data-yes]")!);

        Assert.Equal(["Share False", "Connect Combo Coach"], _sent);
        Assert.Equal(["Combo Coach", "Folder Counter"], RowsUnder(page, "You connected"));
        Assert.Equal(["Step Stats"], RowsUnder(page, "Until you turned sharing off"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-018")]
    public void OnAndReadByNoneItSaysThatTheNextNewOneWill()
    {
        Assert.Contains("No tool reads your scores through this now, but the next new one will.", Open().Find("[data-start=all] .note").TextContent);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [Trait("Verifies", "TOOLDIR-018")]
    public void APrivateProfileHasALockUnlessItIsStillSharing(bool shares, bool isLocked)
    {
        (_me, _shares) = (_me with { IsPublic = false }, shares);
        Add("Set Planner");

        var page = Open();

        Assert.Equal(isLocked ? 1 : 0, page.FindAll(".ct-locked").Count);
        Assert.Equal(isLocked ? 0 : 1, page.FindAll("[data-start=all] input[role=switch]").Count);
        if (isLocked) Assert.Equal("/Account", page.Find(".ct-locked a").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-018")]
    public async Task ASaveOfTheSwitchThatFailsPutsItBackAndSaysSo()
    {
        Add("Set Planner");
        _refuses = _ => new TimeoutException();
        var page = Open();

        await page.Find("[data-start=all] input[role=switch]").ChangeAsync(new ChangeEventArgs { Value = false });

        Assert.True(page.Find("[data-start=all] input[role=switch]").HasAttribute("data-on"));
        Assert.Contains("That didn’t save.", page.Find("[data-start=all] [role=alert]").TextContent);
        Assert.Equal(["Set Planner"], RowsUnder(page, "Through sharing with all tools"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-018")]
    public async Task UndoAfterTheSwitchWentOffSaysThatItIsNoLongerBlocked()
    {
        var both = new[] { Add("Combo Coach"), Add("Set Planner") };
        var page = Open();
        await Pull(page, false, both);
        await page.Find("[data-start=all] input[role=switch]").ChangeAsync(new ChangeEventArgs { Value = false });

        await PressInAMessage(page, "PutBack", Messages[^1].Act);

        Assert.Equal("2 tools aren’t blocked any more. Turn on sharing with all tools, and they read your scores again.", Messages[^1].Words);
        Assert.Empty(_blocked);
        Assert.Empty(_connected);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-019")]
    [Trait("Verifies", "TOOLDIR-010")]
    public async Task ConnectAsksOnTheSpotAndThenTheToolStandsOpenUnderYouConnected()
    {
        Add("Stream Overlay", "TWISTR", isListed: true, isOnlyDirect: true, players: 23);
        var page = Open();
        var asks = RowOf(page, "Stream Overlay").QuerySelector(".piu-confirm")!;
        Assert.Equal("Let Stream Overlay read your scores?", asks.QuerySelector("[id$=-q]")!.TextContent);
        Assert.Equal("Scores, plates and profile, on every mix. It can’t change anything, and you can end it any time.", asks.QuerySelector("small")!.TextContent);
        Assert.Equal(["Not now", "Connect"], asks.QuerySelectorAll(".answers button").Select(answer => answer.QuerySelector(".yes")?.TextContent ?? answer.TextContent));
        Assert.Empty(_sent);

        await Press(asks.QuerySelector("[data-yes]")!);

        Assert.Equal(["Connect Stream Overlay"], _sent);
        Assert.Equal(["Stream Overlay"], RowsUnder(page, "You connected"));
        var title = RowOf(page, "Stream Overlay").QuerySelector(".title")!;
        Assert.Equal("true", title.GetAttribute("aria-expanded"));
        Assert.IsType<ElementReference>(JSInterop.VerifyFocusAsyncInvoke().Arguments[0]).ShouldBeElementReferenceTo(title);
        Assert.Contains("You connected it yourself on", RowOf(page, "Stream Overlay").TextContent);
        Assert.Equal("Stream Overlay can now read your scores", Messages[^1].Words);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-004")]
    [Trait("Verifies", "TOOLDIR-009")]
    public async Task ASessionToolOpensItsWarningWhoseButtonWaitsForTheTick()
    {
        var tool = Add("Step Ledger", "MAPLEBAR", isListed: true, isSession: true, players: 675);
        var page = Open();
        var row = RowOf(page, "Step Ledger");
        Assert.Null(row.QuerySelector(".piu-confirm"));
        Assert.Equal($"session-{tool.Id}", ButtonIn(row, "Connect").GetAttribute("commandfor"));
        var warning = page.Find($"dialog[id='session-{tool.Id}']");
        Assert.Equal(("none", "Step Ledger needs your PIUGame session"), (warning.GetAttribute("closedby"), warning.QuerySelector("h2")!.TextContent));
        Assert.True(Trust().HasAttribute("disabled"));

        await Tick().ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.False(Trust().HasAttribute("disabled"));
        await page.Find("dialog").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Open = true });
        Assert.True(Trust().HasAttribute("disabled"));
        await Tick().ChangeAsync(new ChangeEventArgs { Value = true });
        await Press(Trust());

        Assert.Equal(["Connect with the session Step Ledger"], _sent);
        Assert.Equal(["Step Ledger"], RowsUnder(page, "You connected"));
        Assert.Equal("Step Ledger can now read your scores, and gets your PIUGame session at every import", Messages[^1].Words);
        return;

        IElement Trust() => ButtonIn(page.Find("dialog .foot"), "I trust MAPLEBAR — connect");
        IElement Tick() => page.Find("dialog input[type=checkbox]");
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-005")]
    public async Task AToolThatIsNotListedShowsItsNameAndItsMakerAndNothingElseOfItsOwn()
    {
        Add("Rival Tally", "WOLFGAIT");
        Add("Set Planner", "KAIJU7", isConnected: true);
        Add("Combo Coach", "Narae", isListed: true);
        var page = Open();

        foreach (var tool in new[] { "Rival Tally", "Set Planner" })
        {
            await Press(RowOf(page, tool).QuerySelector(".title")!);
            Assert.StartsWith($"{tool} by ", RowOf(page, tool).QuerySelector(".title")!.TextContent);
            Assert.Null(RowOf(page, tool).QuerySelector(".note"));
            Assert.Empty(RowOf(page, tool).QuerySelectorAll("a"));
        }

        await Press(RowOf(page, "Combo Coach").QuerySelector(".title")!);
        Assert.Equal("What Combo Coach does", NoteOf(page, "Combo Coach"));
        Assert.Contains("What Combo Coach does", RowOf(page, "Combo Coach").QuerySelector(".under")!.TextContent);
        Assert.Equal(["Visit site", "Its source code"], RowOf(page, "Combo Coach").QuerySelectorAll("a").Select(link => link.TextContent.Replace("(opens a new tab)", "").Trim()));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-005")]
    public async Task OneRowIsOpenAtATimeAndAPressOnItClosesIt()
    {
        Add("Combo Coach");
        Add("Set Planner");
        var page = Open();
        Assert.Empty(Opened());

        await Press(RowOf(page, "Combo Coach").QuerySelector(".title")!);
        Assert.Equal(["Combo Coach"], Opened());
        await Press(RowOf(page, "Set Planner").QuerySelector(".title")!);
        Assert.Equal(["Set Planner"], Opened());
        await Press(RowOf(page, "Set Planner").QuerySelector(".title")!);
        Assert.Empty(Opened());
        return;

        string[] Opened() => page.FindAll("[data-unfolds=open] .title").Select(title => title.FirstChild!.TextContent.Trim()).ToArray();
    }

    [Theory]
    [InlineData(true, "Disconnect Step Stats")]
    [InlineData(false, "Block Step Stats")]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task TheButtonInAnOpenedRowDoesWhatTheSwitchDoes(bool isConnected, string says)
    {
        Add("Step Stats", isConnected: isConnected, isOnlyDirect: isConnected);
        var page = Open();
        await Press(RowOf(page, "Step Stats").QuerySelector(".title")!);

        await Press(ButtonIn(RowOf(page, "Step Stats"), says));

        Assert.Equal(["Block Step Stats"], _sent);
        Assert.Equal("No tools can read your scores", Hub(page));
        if (isConnected) return;
        await Press(ButtonIn(RowOf(page, "Step Stats"), "Let it read them again"));
        Assert.Equal("1 tool can read your scores", Hub(page));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-006")]
    [Trait("Verifies", "TOOLDIR-007")]
    [Trait("Verifies", "INSIGHT-003")]
    public async Task ASiteOnlyToolIsVisitedAndThatAndItsSourceCountAsClicks()
    {
        var site = Add("Chart Digger", "QUADRANT", isListed: true, kind: ToolKind.ListingOnly);
        var page = Open();
        var row = RowOf(page, "Chart Digger");
        var visit = ButtonIn(row, "Visit");
        Assert.DoesNotContain(row.QuerySelectorAll(".under a").Single(link => link.TextContent.Contains("Visit site")).Attributes, each => each.Name.StartsWith("blazor:onclick", StringComparison.Ordinal));
        Assert.Equal(("https://tool.example/", "_blank"), (visit.GetAttribute("href"), visit.GetAttribute("target")));
        Assert.Equal("Site only", row.QuerySelector(".end")!.TextContent.Trim());
        Assert.DoesNotContain("player", row.QuerySelector(".line")!.TextContent);

        await Press(visit.ParentElement!);
        await Press(RowOf(page, "Chart Digger").QuerySelectorAll(".under a").Single(link => link.TextContent.Contains("Its source code")));

        Assert.Equal([site.Id, site.Id], _clicks);
    }

    [Theory]
    [InlineData(1, "1 player")]
    [InlineData(1113, "1,113 players")]
    [Trait("Verifies", "TOOLDIR-005")]
    public void MoreToolsCountsPlayers(int players, string says)
    {
        Add("Folder Counter", isListed: true, isOnlyDirect: true, players: players);

        Assert.Equal(says, RowOf(Open(), "Folder Counter").QuerySelector(".end")!.TextContent.Trim());
    }

    [Theory]
    [InlineData(1, "Your tool")]
    [InlineData(2, "Your tools")]
    [Trait("Verifies", "TOOLDIR-002")]
    [Trait("Verifies", "TOOLDIR-006")]
    public void AnOwnToolThatIsListedSaysYoursAndOpensItsConsole(int made, string says)
    {
        var mine = Add("Arrow Almanac", "NIGHTJAR", isListed: true, isMine: true, isSession: true);
        _madeByMe = made;

        var page = Open();

        var row = RowOf(page, "Arrow Almanac");
        Assert.Contains("Yours", row.QuerySelector(".end")!.TextContent);
        Assert.Equal($"/Developers/{mine.Id}", ButtonIn(row, "Open its console").GetAttribute("href"));
        Assert.Contains("It’s your own tool.", row.QuerySelector(".under")!.TextContent);
        Assert.Equal("/Developers", ButtonIn(page.Find(".piu-pagehead"), says).GetAttribute("href"));
        Assert.DoesNotContain("Create a tool", page.Markup);
        Assert.Empty(page.FindAll("dialog"));
    }

    [Theory]
    [InlineData(2, "Review queue (2)")]
    [InlineData(0, "Review queue")]
    [Trait("Verifies", "TOOLDIR-002")]
    public void TheMaintainerSeesHowManyToolsWait(int waiting, string says)
    {
        Assert.DoesNotContain("Review queue", Open().Markup);
        (_me, _waiting) = (Owner, waiting);

        var page = Open();

        Assert.Equal("/Admin/CommunityTools", ButtonIn(page.Find(".piu-pagehead"), says).GetAttribute("href"));
        Assert.Equal("/Developers", ButtonIn(page.Find(".piu-pagehead"), "Create a tool").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-010")]
    public async Task ARefusalPutsTheSwitchBackAndSaysWhy()
    {
        var three = new[] { Add("Combo Coach"), Add("Set Planner"), Add("Step Stats") };
        _refuses = said => said.EndsWith("Set Planner", StringComparison.Ordinal) ? new Refused("That tool doesn't exist, or isn't yours.") : null;
        var page = Open();

        await Pull(page, false, three);

        Assert.Equal((false, true, false), (IsOn(page, "Combo Coach"), IsOn(page, "Set Planner"), IsOn(page, "Step Stats")));
        Assert.Equal([("That tool doesn't exist, or isn't yours.", "danger"), ("2 tools can no longer read your scores", null)], Messages.Select(said => (said.Words, said.Tone)));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-010")]
    public async Task AConnectionThatIsRefusedSharesNothingSaysWhyAndLeavesTheRow()
    {
        Add("Stream Overlay", isListed: true, isOnlyDirect: true);
        _refuses = _ => new Refused("This tool now asks for your PIUGame session, not just your scores.");
        var page = Open();

        await Press(RowOf(page, "Stream Overlay").QuerySelector("[data-yes]")!);

        Assert.Equal(["Stream Overlay"], RowsUnder(page, "More tools"));
        Assert.Equal(("This tool now asks for your PIUGame session, not just your scores.", "danger"), (Messages.Single().Words, Messages.Single().Tone));
        Assert.Equal(2, _readings);
    }

    [Fact]
    [Trait("Verifies", "PAGE-014")]
    public async Task WhatBrokeInsideIsNeverShown()
    {
        Add("Set Planner");
        _refuses = _ => new InvalidOperationException("Timeout expired on sql-01");
        var page = Open();

        await Switch(page, "Set Planner", false);

        Assert.Equal("That didn’t work.", Messages.Single().Words);
        Assert.True(IsOn(page, "Set Planner"));
    }

    [Theory]
    [InlineData("https://piuscores.example/CommunityTools/Invite/2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c/")]
    [InlineData("  2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c ")]
    [Trait("Verifies", "TOOLDIR-013")]
    public async Task AnInviteLinkOrItsCodeLeadsToItsPage(string pasted)
    {
        var page = Open();
        Assert.True(ButtonIn(page.Find(".ct-invite"), "Continue").HasAttribute("disabled"));

        await page.Find(".ct-invite input").ChangeAsync(new ChangeEventArgs { Value = pasted });
        await Press(ButtonIn(page.Find(".ct-invite"), "Continue"));

        Assert.Equal("http://localhost/CommunityTools/Invite/2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c", Location);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-013")]
    public async Task AnythingElseIsSaidNotToBeAnInviteLink()
    {
        var page = Open();

        await page.Find(".ct-invite input").ChangeAsync(new ChangeEventArgs { Value = "https://tool.example/join" });

        Assert.Contains("That isn’t an invite link. One ends in a long code, like", page.Find(".ct-invite").TextContent);
        Assert.True(ButtonIn(page.Find(".ct-invite"), "Continue").HasAttribute("disabled"));
    }

    private sealed class Refused(string message) : CommunityToolsException(message);
}
