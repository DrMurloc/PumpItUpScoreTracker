using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityToolsInvitationTests : ComponentTestBase
{
    private static readonly Guid Code = Guid.Parse("2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c");
    private static readonly Guid ToolId = Guid.Parse("6d0c1b52-7f3e-4a98-8b21-94c5e0a7d3f6");
    private static readonly DateTimeOffset AMonthAgo = new(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

    private static readonly ToolInvitePreview StepStats = new(ToolId, "Step Stats", "Your score spread in every folder.", null, "KAIJU7", false, false, 3, null, ToolKind.Integrated, true);

    private static readonly ToolInvitePreview StepLedger = StepStats with { Name = "Step Ledger", OwnerName = "MAPLEBAR", IsPublic = true, RequiresPiuGameSession = true, Url = "https://tool.example/", RepositoryUrl = "https://github.com/example/tool" };

    private readonly List<string> _sent = [];

    private ToolInvitePreview? _tool = StepStats;
    private ToolOnMyPage? _reading;
    private Guid _maker = Guid.NewGuid();
    private Func<ConnectToolCommand, Task> _answers = _ => Task.CompletedTask;
    private User _me = new(Guid.Parse("4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75"), Name.From("NIGHTJAR"), true, null, new Uri("https://example.invalid/nightjar.png"), null);

    public CommunityToolsInvitationTests()
    {
        this.RenderInteractive();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(() => _me);
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Toggles.Set(FeatureToggle.CommunityToolsPages, FeatureState.Live);

        Mediator.Setup(m => m.Send(It.IsAny<GetToolInvitePreviewQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _tool);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityToolsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new MyCommunityTools(false, _reading == null ? [] : [_reading], [], 0, 0));
        Mediator.Setup(m => m.Send(It.IsAny<GetToolOwnerQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _maker);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolConnectionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PlayerToolConnectionRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<ConnectToolCommand>(), It.IsAny<CancellationToken>())).Returns((ConnectToolCommand sent, CancellationToken _) =>
        {
            Assert.Equal(ToolId, sent.ToolId);
            _sent.Add(sent.AcceptedSessionSharing ? "Connect with the session" : "Connect");
            return _answers(sent);
        });
    }

    private string[] Asked => Mediator.Invocations.Select(call => call.Arguments[0].GetType().Name).ToArray();

    private (string Words, string Tone)[] Messages => JSInterop.Invocations["PIU.toast"].Select(shown => JsonSerializer.SerializeToElement(shown.Arguments[1], new JsonSerializerOptions(JsonSerializerDefaults.Web)))
        .Select(said => (said.GetProperty("words").GetString()!, said.GetProperty("tone").GetString()!)).ToArray();

    private static string Words(INode around) => Regex.Replace(string.Join(' ', around.Descendants<IText>().Select(text => text.Data)), @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();

    private static string Card(IRenderedFragment page) => Words(page.Find(".ct-card"));

    private static IElement Pressable(IRenderedFragment page, string words) => page.FindAll("button, a").Single(each => Words(each) == words);

    private static bool Has(IRenderedFragment page, string words) => page.FindAll("button, a").Any(each => Words(each) == words);

    private static Task Press(IElement button) => button.ClickAsync(new MouseEventArgs());

    private static (string? Kind, bool IsPlanned, bool IsFresh) Line(IRenderedFragment page)
    {
        var line = page.Find(".ct-card .piu-line[data-large]");
        return (line.GetAttribute("data-wire"), line.HasAttribute("data-planned"), line.HasAttribute("data-fresh"));
    }

    private void SignOut()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        CurrentUser.SetupGet(c => c.User).Throws<InvalidOperationException>();
    }

    private void ItReadsMe(DateTimeOffset? since) => _reading = new ToolOnMyPage(ToolId, _tool!.Name, _tool.OwnerName, _tool.RequiresPiuGameSession, null) { ConnectedAt = since };

    private IRenderedFragment Open() => Render(builder =>
    {
        builder.OpenComponent<MudBlazor.MudDialogProvider>(0);
        builder.CloseComponent();
        builder.OpenComponent<ToolInvite>(1);
        builder.AddAttribute(2, nameof(ToolInvite.Code), Code);
        builder.CloseComponent();
    });

    [Theory]
    [InlineData(FeatureState.Dark, "visitor", false)]
    [InlineData(FeatureState.Dark, "player", false)]
    [InlineData(FeatureState.Dark, "owner", false)]
    [InlineData(FeatureState.SemiDark, "visitor", false)]
    [InlineData(FeatureState.SemiDark, "player", false)]
    [InlineData(FeatureState.SemiDark, "owner", true)]
    [InlineData(FeatureState.Live, "visitor", true)]
    [InlineData(FeatureState.Live, "player", true)]
    public void TheToggleDecidesWhichPageStandsAtTheAddress(FeatureState state, string who, bool isNew)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        if (who == "visitor") SignOut();
        if (who == "owner") _me = Owner;

        var page = Open();

        Assert.Equal((isNew ? 1 : 0, isNew ? 0 : 1), (page.FindAll(".ct-page").Count, page.FindAll(".mud-paper").Count));
        string[] ofAPlayer = isNew ? ["GetMyCommunityToolsQuery", "GetToolOwnerQuery"] : ["GetMyToolConnectionsQuery"];
        Assert.Equal(["GetToolInvitePreviewQuery", .. who == "visitor" ? [] : ofAPlayer], Asked);
    }

    [Theory]
    [InlineData(true, "No thanks Connect Step Stats Connecting one tool you trust works fine on a private profile — it's a direct connection, not public sharing. Your profile stays private and no other tool gains access.")]
    [InlineData(false, "Sign in to continue You'll come back here after signing in. Nothing is shared until you press Connect.")]
    public async Task WithTheToggleOffTodaysPageSaysAndDoesWhatItDid(bool isSignedIn, string offers)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, FeatureState.Dark);
        _me = _me with { IsPublic = false };
        if (!isSignedIn) SignOut();

        var page = Open();

        Assert.Equal("Step Stats invited you to connect Your score spread in every folder. Private tool by KAIJU7 3 Players What it will be able to read " +
                     $"Your scores, your plates and your player profile, on every mix you've played. It cannot record scores, change anything, or act as you. {offers}", Words(page.Find(".mud-paper")));
        if (!isSignedIn) return;
        await Press(Pressable(page, "Connect Step Stats"));
        Assert.Empty(_sent);
        await Press(Pressable(page, "Connect"));
        Assert.Equal(["Connect"], _sent);
        Assert.Contains("Step Stats can now read your scores Community Tools", Words(page.Find(".mud-paper")));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-015")]
    [Trait("Verifies", "TOOLDIR-016")]
    public void BeforeItIsConnectedThePageSaysWhoWouldReadWhatOfWhom()
    {
        var page = Open();

        Assert.Equal("NIGHTJAR scores, plates, profile Step Stats Step Stats invited you to connect Your score spread in every folder. Not in the directory by KAIJU7 3 players " +
                     "What it will be able to read Your scores, your plates and your player profile, on every mix you’ve played. It cannot record scores, change anything, or act as you. " +
                     "Connect Step Stats No thanks", Card(page));
        Assert.Equal(("could-be", true, false), Line(page));
        Assert.Equal("/CommunityTools", Pressable(page, "No thanks").GetAttribute("href"));
        Assert.Empty(page.FindAll("dialog"));
        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-009")]
    [Trait("Verifies", "TOOLDIR-010")]
    [Trait("Verifies", "SHARE-006")]
    public async Task OnePressConnectsAndTheLineFills()
    {
        var answer = new TaskCompletionSource();
        _answers = _ => answer.Task;
        var page = Open();
        var asked = Asked.Length;

        var press = Press(Pressable(page, "Connect Step Stats"));

        Assert.Equal(["Connect"], _sent);
        Assert.Equal(("true", "could-be"), (Pressable(page, "Connect Step Stats").GetAttribute("aria-busy"), Line(page).Kind));
        await Press(Pressable(page, "Connect Step Stats"));
        answer.SetResult();
        await press;

        Assert.Equal(("picked", false, true), Line(page));
        Assert.Equal("NIGHTJAR scores, plates, profile Step Stats Step Stats can now read your scores You can end it any time on Community Tools. Your score spread in every folder. " +
                     "Not in the directory by KAIJU7 4 players See who reads your scores", Card(page));
        Assert.Equal("/CommunityTools", Pressable(page, "See who reads your scores").GetAttribute("href"));
        Assert.Equal(["ConnectToolCommand"], Asked[asked..]);
        Assert.Single(JSInterop.Invocations["Blazor._internal.domWrapper.focus"]);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-009")]
    [Trait("Verifies", "PGSESS-004")]
    public async Task ASessionToolSharesNothingBeforeTheButtonOfItsWarning()
    {
        _tool = StepLedger;
        var page = Open();
        Assert.Equal(("careful", true, false), Line(page));
        Assert.Equal("This tool asks for your PIUGame session That is control of your PIUGame account, not just your scores. You’ll see the full warning before anything is shared.", Words(page.Find(".ct-card .gives")));
        Assert.DoesNotContain("What it will be able to read", Card(page));

        var connect = Pressable(page, "Connect Step Ledger");
        Assert.Equal(($"session-{ToolId}", "show-modal"), (connect.GetAttribute("commandfor"), connect.GetAttribute("command")));
        Assert.DoesNotContain(connect.Attributes, each => each.Name.StartsWith("blazor:onclick", StringComparison.Ordinal));
        Assert.Equal("Step Ledger needs your PIUGame session", page.Find($"dialog[id='session-{ToolId}'] h2").TextContent);
        Assert.True(Trust().HasAttribute("disabled"));
        await page.Find("dialog input[type=checkbox]").ChangeAsync(new ChangeEventArgs { Value = true });
        Assert.Empty(_sent);
        await Press(Trust());

        Assert.Equal(["Connect with the session"], _sent);
        Assert.Equal(("careful", false, true), Line(page));
        Assert.StartsWith("NIGHTJAR scores and PIUGame session Step Ledger Step Ledger can now read your scores It also gets your PIUGame session at every import, until you disconnect it on Community Tools.", Card(page));
        return;

        IElement Trust() => Pressable(page, "I trust MAPLEBAR — connect");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "TOOLDIR-016")]
    public void AVisitorSignsInFirstAndNothingIsSharedOrAskedForThem(bool isSession)
    {
        if (isSession) _tool = StepLedger;
        SignOut();

        var page = Open();

        Assert.Equal("/Login?returnUrl=%2FCommunityTools%2FInvite%2F2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c", Pressable(page, "Sign in to continue").GetAttribute("href"));
        Assert.EndsWith("Sign in to continue You’ll come back here after signing in. Nothing is shared until you press Connect.", Card(page));
        Assert.StartsWith("You scores", Card(page));
        Assert.DoesNotContain("Connect Step", Card(page));
        Assert.Empty(page.FindAll("dialog"));
        Assert.Equal(["GetToolInvitePreviewQuery"], Asked);
    }

    [Theory]
    [InlineData("connected", "picked", "You connected it on 26 Nov 2026 UTC. This link changed nothing.")]
    [InlineData("shared", "shared", "It does because you share with all tools. This link changed nothing.")]
    [InlineData("mine", "shared", "It’s your own tool.")]
    [Trait("Verifies", "TOOLDIR-016")]
    [Trait("Verifies", "SHARE-007")]
    public void AToolThatReadsThemAlreadySaysWhyAndThatTheLinkChangedNothing(string how, string line, string why)
    {
        if (how == "mine") _maker = _me.Id;
        else ItReadsMe(how == "connected" ? AMonthAgo : null);

        var page = Open();

        Assert.StartsWith($"NIGHTJAR scores, plates, profile Step Stats Step Stats already reads your scores {why} Your score spread in every folder.", Card(page));
        Assert.Equal((line, false, false), Line(page));
        Assert.False(Has(page, "Connect Step Stats"));
        Assert.Equal("/CommunityTools", Pressable(page, "See who reads your scores").GetAttribute("href"));
        Assert.Empty(_sent);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-016")]
    public void ASessionToolThatReadsThemAlreadySaysWhatElseItGets()
    {
        _tool = StepLedger;
        ItReadsMe(AMonthAgo);

        var page = Open();

        Assert.Contains("Step Ledger already reads your scores It also gets your PIUGame session at every import, until you disconnect it on Community Tools.", Card(page));
        Assert.Empty(page.FindAll("dialog"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [Trait("Verifies", "TOOLDIR-016")]
    [Trait("Verifies", "SHARE-003")]
    public void AToolThatCannotTakePlayersYetHasNothingToPressAndTheSameLinkWorksOnceItCan(bool isSignedIn, bool isSession)
    {
        _tool = (isSession ? StepLedger : StepStats) with { CanTakePlayers = false, ConnectedPlayers = 0 };
        if (!isSignedIn) SignOut();

        var page = Open();

        Assert.Equal($"{(isSignedIn ? "NIGHTJAR" : "You")} {_tool.Name} {_tool.Name} can’t connect players yet Its maker still has to link a Discord account, so DrMurloc, who runs PIU Scores, can reach them if anything goes wrong. " +
                     $"Nothing has been shared. Keep the link: it works as soon as they have. {(isSession ? "In" : "Not in")} the directory by {_tool.OwnerName} 0 players Browse tools", Card(page));
        Assert.Equal(("broken", false, false), Line(page));
        Assert.Equal("/CommunityTools", Assert.Single(page.FindAll(".ct-card :is(button, a)")).GetAttribute("href"));
        Assert.Empty(page.FindAll("dialog"));
        _tool = _tool with { CanTakePlayers = true };
        Assert.True(Has(Open(), isSignedIn ? $"Connect {_tool.Name}" : "Sign in to continue"));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-016")]
    public void SomebodyItReadsAlreadyIsNotToldThatItCannotConnectPlayers()
    {
        _tool = StepStats with { CanTakePlayers = false };
        ItReadsMe(AMonthAgo);

        Assert.Contains("Step Stats already reads your scores", Card(Open()));
    }

    [Theory]
    [InlineData(true, "NIGHTJAR")]
    [InlineData(false, "You")]
    [Trait("Verifies", "TOOLDIR-014")]
    public void ALinkThatDoesNotWorkSaysSo(bool isSignedIn, string who)
    {
        _tool = null;
        if (!isSignedIn) SignOut();

        var page = Open();

        Assert.Equal($"{who} This invite link doesn’t work It may have been revoked, or the tool may be gone. Ask whoever sent it for a fresh link. Browse tools", Card(page));
        Assert.Equal(("broken", false, false), Line(page));
        Assert.Equal("/CommunityTools", Pressable(page, "Browse tools").GetAttribute("href"));
        Assert.Equal(["GetToolInvitePreviewQuery"], Asked);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-014")]
    public void ItSaysNothingOfTheLinkBeforeItKnows()
    {
        var answer = new TaskCompletionSource<ToolInvitePreview?>();
        Mediator.Setup(m => m.Send(It.IsAny<GetToolInvitePreviewQuery>(), It.IsAny<CancellationToken>())).Returns(answer.Task);

        var page = Open();

        Assert.NotEmpty(page.FindAll(".ct-card [aria-busy=true] .piu-skel"));
        Assert.Equal("Loading", Card(page));
        answer.SetResult(null);
        page.WaitForAssertion(() => Assert.Contains("This invite link doesn’t work", Card(page)));
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [Trait("Verifies", "TOOLDIR-017")]
    public void OnlyAPrivateProfileThatCanConnectIsToldThatItStaysPrivate(bool isPublic, bool isConnected, bool isTold)
    {
        _me = _me with { IsPublic = isPublic };
        if (isConnected) ItReadsMe(AMonthAgo);

        Assert.Equal(isTold, Card(Open()).Contains("Your profile is private, and it stays so. This connects one tool directly, and no other tool gains access."));
    }

    [Theory]
    [InlineData(false, "Its words, which nobody has approved", "Its words, which nobody has approved Not in the directory")]
    [InlineData(true, null, "Its maker hasn’t said what it does. In the directory")]
    [Trait("Verifies", "TOOLDIR-015")]
    public void TheDescriptionIsThereWhetherItIsListedOrNot(bool isListed, string? description, string says)
    {
        _tool = StepStats with { IsPublic = isListed, Description = description };

        Assert.Contains(says, Card(Open()));
    }

    [Theory]
    [InlineData(0, "0 players")]
    [InlineData(1, "1 player")]
    [InlineData(1114, "1,114 players")]
    [Trait("Verifies", "TOOLDIR-015")]
    public void ItCountsPlayers(int players, string says)
    {
        _tool = StepStats with { ConnectedPlayers = players };

        Assert.Equal(["by KAIJU7", says], Open().FindAll(".ct-card .tags > span:not(.piu-tag)").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-015")]
    public void ItsSiteAndItsSourceOpenInNewTabs()
    {
        _tool = StepLedger;

        Assert.Equal([("https://tool.example/", "_blank", "Visit site (opens a new tab)"), ("https://github.com/example/tool", "_blank", "Its source code (opens a new tab)")],
            Open().FindAll(".ct-card .more a").Select(link => (link.GetAttribute("href"), link.GetAttribute("target"), Words(link))));
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-010")]
    [Trait("Verifies", "PGSESS-005")]
    public async Task ConnectOnAToolThatWentOverToTheSessionSharesNothingAndSaysWhy()
    {
        var page = Open();
        _tool = StepStats with { RequiresPiuGameSession = true };
        _answers = sent => sent.AcceptedSessionSharing ? Task.CompletedTask : Task.FromException(new Refused("This tool now asks for your PIUGame session, not just your scores."));

        await Press(Pressable(page, "Connect Step Stats"));

        Assert.Equal([("This tool now asks for your PIUGame session, not just your scores.", "danger")], Messages);
        Assert.DoesNotContain("can now read", Card(page));
        Assert.Contains("This tool asks for your PIUGame session", Card(page));
        Assert.Equal($"session-{ToolId}", Pressable(page, "Connect Step Stats").GetAttribute("commandfor"));
        Assert.Equal(["Connect"], _sent);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-010")]
    public async Task ConnectOnAToolThatIsGoneSaysSoAndSoDoesThePage()
    {
        var page = Open();
        _tool = null;
        _answers = _ => Task.FromException(new Refused("That tool doesn't exist, or isn't yours."));

        await Press(Pressable(page, "Connect Step Stats"));

        Assert.Equal("That tool doesn't exist, or isn't yours.", Messages.Single().Words);
        Assert.Contains("This invite link doesn’t work", Card(page));
    }

    [Fact]
    [Trait("Verifies", "PAGE-014")]
    public async Task WhatBrokeInsideIsNeverShownAndTheButtonIsBack()
    {
        _answers = _ => Task.FromException(new InvalidOperationException("Timeout expired on sql-01"));
        var page = Open();
        var before = Card(page);

        await Press(Pressable(page, "Connect Step Stats"));

        Assert.Equal([("That didn’t work.", "danger")], Messages);
        Assert.Equal(before, Card(page));
        Assert.False(Pressable(page, "Connect Step Stats").HasAttribute("aria-busy"));
    }

    private sealed class Refused(string message) : CommunityToolsException(message);
}
