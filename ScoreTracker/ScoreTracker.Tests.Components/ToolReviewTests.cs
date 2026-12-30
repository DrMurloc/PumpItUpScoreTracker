using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Admin;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ToolReviewTests : ComponentTestBase
{
    private const string TheWarning = "This tool asks players for their PIUGame session, not just their scores. Listing it puts that request in front of everyone — each player still has to accept the warning, but only approve this if you know who runs it.";

    private static readonly DateTimeOffset Banned = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private readonly List<object> _sent = [];
    private readonly Dictionary<Guid, ToolMakerBanRecord> _bans = [];

    private List<ToolRecord> _tools = [];
    private Action<object> _answers = _ => { };
    private User _me = Owner;

    public ToolReviewTests()
    {
        this.RenderInteractive();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(() => _me);
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Toggles.Set(FeatureToggle.CommunityToolsPages, FeatureState.SemiDark);
        Script = JSInterop.SetupModule("./js/tool-review.js");
        Script.Mode = JSRuntimeMode.Loose;

        Mediator.Setup(m => m.Send(It.IsAny<GetAllToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _tools.ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetToolsAwaitingReviewQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _tools.Where(tool => tool.Visibility == ToolVisibility.PendingApproval).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetToolMakerBansQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _bans.Values.ToArray());
        Hears<ApproveToolCommand>(sent => Change(sent.ToolId, tool => tool with { Visibility = ToolVisibility.Public }));
        Hears<RejectToolCommand>(sent => Change(sent.ToolId, tool => tool with { Visibility = ToolVisibility.Rejected, RejectionReason = sent.Reason }));
        Hears<BanToolMakerCommand>(sent => Ban(sent.UserId));
        Hears<LiftToolMakerBanCommand>(sent => _bans.Remove(sent.UserId));
    }

    private BunitJSModuleInterop Script { get; }

    private string[] Asked => Mediator.Invocations.Select(call => call.Arguments[0].GetType().Name).ToArray();

    private (string Words, string Tone)[] Messages => JSInterop.Invocations["PIU.toast"].Select(shown => JsonSerializer.SerializeToElement(shown.Arguments[1], new JsonSerializerOptions(JsonSerializerDefaults.Web)))
        .Select(said => (said.GetProperty("words").GetString()!, said.GetProperty("tone").GetString()!)).ToArray();

    private void Hears<TCommand>(Action<TCommand> works) where TCommand : IRequest => Mediator.Setup(m => m.Send(It.IsAny<TCommand>(), It.IsAny<CancellationToken>())).Returns((TCommand sent, CancellationToken _) =>
    {
        _sent.Add(sent);
        _answers(sent);
        works(sent);
        return Task.CompletedTask;
    });

    private void Change(Guid tool, Func<ToolRecord, ToolRecord> how) => _tools = _tools.Select(each => each.Id == tool ? how(each) : each).ToList();

    private void Ban(Guid maker) => _bans[maker] = new ToolMakerBanRecord(maker, "PEPPERJACK", Banned, "Ads on the site");

    private ToolRecord There(ToolRecord tool)
    {
        _tools.Add(tool);
        return tool;
    }

    private IRenderedComponent<CommunityToolsReview> Open(string address = "/Admin/CommunityTools")
    {
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo(address);
        return RenderComponent<CommunityToolsReview>();
    }

    private static string Words(INode around) => Regex.Replace(string.Join(' ', around.Descendants<IText>().Select(text => text.Data)), @"\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1)).Trim();

    private static IElement[] Cards(IRenderedFragment page) => page.FindAll(".piu-grid > .piu-panel").ToArray();

    private static IElement Card(IRenderedFragment page, string tool) => Cards(page).Single(card => Words(card.QuerySelector("h3")!) == tool);

    private static IElement Row(IRenderedFragment page, string tool) => page.FindAll(".piu-lineboard .piu-listrow").Single(row => Words(row.QuerySelector(".title")!).StartsWith($"{tool} by", StringComparison.Ordinal));

    private static IElement Pressable(IElement within, string words) => within.QuerySelectorAll("button, a").Single(each => Words(each) == words);

    private static Task Press(IElement button) => button.ClickAsync(new MouseEventArgs());

    private static Task Type(IElement within, string words) => within.QuerySelector("textarea")!.ChangeAsync(new ChangeEventArgs { Value = words });

    private static string[] Lists(IRenderedFragment page) => page.FindAll(".piu-lineboard .piu-panel").Select(list => $"{Words(list.QuerySelector("h3")!)}: {string.Join(", ", list.QuerySelectorAll(".title").Select(title => Words(title).Split(" by ")[0]))}").ToArray();

    private static string[] Facts(IElement within) => within.QuerySelectorAll(".fact").Select(Words).ToArray();

    [Theory]
    [Trait("Verifies", "REVIEW-001")]
    [Trait("Verifies", "NAV-017")]
    [InlineData(FeatureState.Dark, "visitor", "nothing")]
    [InlineData(FeatureState.Dark, "player", "nothing")]
    [InlineData(FeatureState.Dark, "owner", "today")]
    [InlineData(FeatureState.SemiDark, "visitor", "nothing")]
    [InlineData(FeatureState.SemiDark, "player", "nothing")]
    [InlineData(FeatureState.SemiDark, "owner", "new")]
    [InlineData(FeatureState.Live, "visitor", "nothing")]
    [InlineData(FeatureState.Live, "player", "nothing")]
    [InlineData(FeatureState.Live, "owner", "new")]
    public void OnlyTheMaintainerHasAPageAndTheToggleSaysWhich(FeatureState state, string who, string page)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        if (who != "owner") _me = new User(Guid.NewGuid(), Name.From("NIGHTJAR"), true, null, new Uri("https://example.invalid/a.png"), null);
        if (who == "visitor")
        {
            CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
            CurrentUser.SetupGet(c => c.User).Throws<InvalidOperationException>();
        }

        There(ToolsToReview.Waiting("Set Planner"));

        var opened = Open();

        Assert.Equal((page == "new" ? 1 : 0, page == "nothing"), (opened.FindAll(".ct-page").Count, Words(opened.Nodes.First().ParentElement!) == "Admins only"));
        Assert.Equal(page != "nothing", opened.Markup.Contains("Set Planner"));
        Assert.Equal(page switch
        {
            "new" => ["GetAllToolsQuery", "GetToolMakerBansQuery"],
            "today" => ["GetToolsAwaitingReviewQuery", "GetAllToolsQuery", "GetToolMakerBansQuery"],
            _ => Array.Empty<string>()
        }, Asked);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void ItSaysThatNothingWaitsOnlyOnceItKnows()
    {
        var answer = new TaskCompletionSource<IReadOnlyList<ToolRecord>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetAllToolsQuery>(), It.IsAny<CancellationToken>())).Returns(answer.Task);

        var page = Open();

        Assert.DoesNotContain("Nothing waiting.", page.Markup);
        Assert.NotEmpty(page.FindAll("[aria-busy=true]"));
        answer.SetResult([ToolsToReview.Tool("Step Stats", 1131)]);
        page.WaitForAssertion(() => Assert.Equal("Nothing waiting. Tools appear here when a maker asks to be listed publicly.", Words(page.Find(".piu-empty"))));
        Assert.Equal(["Community tools awaiting review 0", "All tools 1"], page.FindAll(".piu-sectionhead .line").Select(Words));
        Assert.Empty(page.FindAll("[aria-busy=true]"));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void ACardShowsWhatPlayersWillReadAndWhoIsAsking()
    {
        There(ToolsToReview.Waiting("Session Mirror", 1) with { WebhookMode = WebhookMode.PiuGameSession, MakerDiscordHandle = null, CreatedAt = ToolsToReview.Registered.AddDays(9) });
        There(ToolsToReview.Waiting("Pad Finder") with { Kind = ToolKind.ListingOnly, MakerDiscordId = null, MakerDiscordHandle = null, Url = null, RepositoryUrl = null, RepositoryOwner = null, CreatedAt = ToolsToReview.Registered.AddDays(4) });
        There(ToolsToReview.Waiting("Set Planner", 1113) with { WebhookMode = WebhookMode.ScorePush });

        var page = Open();

        Assert.Equal(["Community tools awaiting review 3", "All tools 3"], page.FindAll(".piu-sectionhead .line").Select(Words));
        Assert.Equal([
            "Whoever connects scores, plates, profile Set Planner by KAIJU7 · 1,113 players already Plans a set night.",
            "Whoever connects only a visit Pad Finder by KAIJU7 Plans a set night.",
            $"Whoever connects scores and PIUGame session Session Mirror by KAIJU7 · 1 player already It asks for the PIUGame session {TheWarning} Plans a set night."
        ], Cards(page).Select(card => Words(card)[..Words(card).IndexOf(" Link ", StringComparison.Ordinal)]));
        Assert.Equal(["waiting", "could-be", "careful"], Cards(page).Select(card => card.QuerySelector(".piu-line")!.GetAttribute("data-wire")));
        Assert.Equal(["Link tool.example (opens a new tab)", "Source kaiju7 (opens a new tab)", "Delivery Score Push", "Registered 8 Aug 2026 UTC", "Discord @kaiju.seven (opens a new tab)"], Facts(Card(page, "Set Planner")));
        Assert.Equal(["Link None given", "Source No source published", "Delivery None", "Registered 12 Aug 2026 UTC", "Discord Not linked"], Facts(Card(page, "Pad Finder")));
        Assert.Equal(["Delivery PIUGame session", "Registered 17 Aug 2026 UTC", "Discord View on Discord (opens a new tab)"], Facts(Card(page, "Session Mirror"))[2..]);
        Assert.Equal(["https://tool.example/", "https://github.com/kaiju7/tool", "https://discord.com/users/123456789012345678"], Card(page, "Set Planner").QuerySelectorAll("a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public async Task ApproveListsTheToolAtOnce()
    {
        var planner = There(ToolsToReview.Waiting("Set Planner"));
        There(ToolsToReview.Waiting("Pad Finder"));
        var page = Open();

        await Press(Pressable(Card(page, "Set Planner"), "Approve"));

        Assert.Equal([new ApproveToolCommand(planner.Id, "Set Planner", planner.Description, planner.Url, planner.RepositoryUrl)], _sent);
        Assert.Equal([("Set Planner is listed", "ok")], Messages);
        Assert.Equal("Pad Finder", Words(Assert.Single(Cards(page)).QuerySelector("h3")!));
        Assert.Contains("Listed", Words(Row(page, "Set Planner").QuerySelector(".end")!));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-006")]
    public async Task RejectAsksOnTheCardAndWaitsForAReason()
    {
        var planner = There(ToolsToReview.Waiting("Set Planner"));
        There(ToolsToReview.Waiting("Pad Finder"));
        var page = Open();
        var before = Card(page, "Set Planner").QuerySelector(".foot")!.InnerHtml;

        await Press(Pressable(Card(page, "Set Planner"), "Reject"));

        Assert.Equal("What should they change?", Words(Card(page, "Set Planner").QuerySelector(".foot label")!));
        Assert.EndsWith("The maker sees this on their tool page. Not now Reject Set Planner", Words(Card(page, "Set Planner").QuerySelector(".foot")!));
        Assert.Equal("Reject Approve", Words(Card(page, "Pad Finder").QuerySelector(".foot")!));
        Assert.True(Pressable(Card(page, "Set Planner"), "Reject Set Planner").HasAttribute("disabled"));
        await Type(Card(page, "Set Planner"), "   ");
        Assert.True(Pressable(Card(page, "Set Planner"), "Reject Set Planner").HasAttribute("disabled"));

        await Press(Pressable(Card(page, "Set Planner"), "Not now"));

        Assert.Equal(Regex.Replace(before, "blazor:\\w+=\"\\d+\"", "", RegexOptions.None, TimeSpan.FromSeconds(1)),
            Regex.Replace(Card(page, "Set Planner").QuerySelector(".foot")!.InnerHtml, "blazor:\\w+=\"\\d+\"", "", RegexOptions.None, TimeSpan.FromSeconds(1)));
        Assert.Empty(_sent);
        Assert.Equal([$"#why-{planner.Id} textarea", $"#reject-{planner.Id}"], Script.Invocations["focus"].Select(asked => asked.Arguments[0]));

        await Press(Pressable(Card(page, "Set Planner"), "Reject"));
        await Type(Card(page, "Set Planner"), "Say what it reads.");
        await Press(Pressable(Card(page, "Set Planner"), "Reject Set Planner"));

        Assert.Equal([new RejectToolCommand(planner.Id, "Say what it reads.")], _sent);
        Assert.Equal([("Set Planner was turned down. Its maker reads why on their tool’s page.", "ok")], Messages);
        Assert.Single(Cards(page));
        Assert.Contains("You said Say what it reads.", Facts(Row(page, "Set Planner")));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-006")]
    public async Task AReasonThatIsLongerThanItCanBeKeptIsNotSent()
    {
        There(ToolsToReview.Waiting("Set Planner"));
        var page = Open();
        await Press(Pressable(Card(page, "Set Planner"), "Reject"));

        await Type(Card(page, "Set Planner"), new string('x', 501));
        Assert.True(Pressable(Card(page, "Set Planner"), "Reject Set Planner").HasAttribute("disabled"));

        await Type(Card(page, "Set Planner"), new string('x', 500));
        Assert.False(Pressable(Card(page, "Set Planner"), "Reject Set Planner").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public async Task WhatIsRefusedSaysSoAndThePageReadsItselfAgain()
    {
        There(ToolsToReview.Waiting("Set Planner"));
        var page = Open();
        _answers = _ =>
        {
            _tools.Clear();
            throw new Refused();
        };

        await Press(Pressable(Card(page, "Set Planner"), "Approve"));

        Assert.Equal([("That tool doesn't exist, or isn't yours.", "danger")], Messages);
        Assert.Empty(Cards(page));
        Assert.Contains("Nothing waiting.", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public async Task ToolThatChangedMeanwhileShowsWhatItSaysNow()
    {
        var planner = There(ToolsToReview.Waiting("Set Planner"));
        var page = Open();
        _answers = _ =>
        {
            Change(planner.Id, tool => tool with { Description = "Something else entirely." });
            throw new Refused();
        };

        await Press(Pressable(Card(page, "Set Planner"), "Approve"));

        Assert.Equal("danger", Assert.Single(Messages).Tone);
        Assert.Contains("Something else entirely.", Words(Card(page, "Set Planner")));
        _answers = _ => { };
        await Press(Pressable(Card(page, "Set Planner"), "Approve"));
        Assert.Equal("Something else entirely.", Assert.IsType<ApproveToolCommand>(_sent[^1]).Description);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public async Task WhatDoesntGetThroughSaysSoAndCanBePressedAgain()
    {
        There(ToolsToReview.Waiting("Set Planner"));
        var page = Open();
        _answers = _ => throw new TimeoutException();

        await Press(Pressable(Card(page, "Set Planner"), "Approve"));

        Assert.Equal([("That didn’t work.", "danger")], Messages);
        Assert.Null(Pressable(Card(page, "Set Planner"), "Approve").GetAttribute("aria-busy"));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public async Task AnAnswerThatIsLateDoesntBringBackWhatWasApprovedSince()
    {
        There(ToolsToReview.Waiting("Set Planner"));
        There(ToolsToReview.Waiting("Pad Finder"));
        var page = Open();
        var (slow, stale) = (new TaskCompletionSource<IReadOnlyList<ToolRecord>>(), Array.Empty<ToolRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetAllToolsQuery>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            stale = _tools.ToArray();
            return slow.Task;
        });
        var first = Press(Pressable(Card(page, "Set Planner"), "Approve"));
        Mediator.Setup(m => m.Send(It.IsAny<GetAllToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _tools.ToArray());

        await Press(Pressable(Card(page, "Pad Finder"), "Approve"));
        slow.SetResult(stale);
        await first;

        Assert.Empty(Cards(page));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-002")]
    [Trait("Verifies", "REVIEW-009")]
    public void EveryToolStandsInAListByWhomItReadsWithItsLine()
    {
        There(ToolsToReview.Tool("Step Ledger", 675) with { WebhookMode = WebhookMode.PiuGameSession, Visibility = ToolVisibility.Public });
        There(ToolsToReview.Tool("Score Cards", 1) with { AcceptsAllToolsShare = false, Visibility = ToolVisibility.Rejected });
        There(ToolsToReview.Waiting("Set Planner", 1113));
        There(ToolsToReview.Tool("Pad Log") with { CanTakePlayers = false, MakerDiscordId = null, MakerDiscordHandle = null, RepositoryUrl = null, RepositoryOwner = null });
        There(ToolsToReview.Tool("Cabinet Atlas") with { Kind = ToolKind.ListingOnly, RepositoryUrl = null, RepositoryOwner = null });

        var page = Open();

        Assert.Equal(["Tools that read only who connected: Step Ledger, Score Cards", "Tools that read everybody who shares with all: Set Planner", "Tools that read nobody: Cabinet Atlas, Pad Log"], Lists(page));
        Assert.Equal([("own", "careful"), ("own", "picked"), ("all", "shared"), ("own", null), ("own", null)], page.FindAll(".piu-lineend").Select(end => (end.GetAttribute("data-from")!, end.GetAttribute("data-wire"))));
        Assert.Equal(["Players who connected themselves", "Players who share with all tools 1 tool reads them, unless a player blocked one."], page.FindAll(".piu-linestart").Select(Words));
        Assert.Equal(["Listed 675 players", "Turned down 1 player", "Awaiting review 1,113 players", "Site only Not listed", "Not listed 0 players"], page.FindAll(".piu-lineboard .end").Select(Words));
        Assert.Equal(["No source published", "No Discord linked, so it takes nobody · No source published"], page.FindAll(".piu-lineboard .words > .note").Select(Words));
        Assert.All(_tools, tool => Assert.Equal($"/Developers/{tool.Id}", Pressable(Row(page, tool.Name), "Manage").GetAttribute("href")));
        page.HasWhatItsScriptLooksFor("#tool-review .piu-listrow[id] a[href^='/Developers/']");
    }

    [Fact]
    [Trait("Verifies", "REVIEW-009")]
    public async Task ARowOpensInItsPlaceWithTheRestAndTheBan()
    {
        There(ToolsToReview.Tool("Step Stats", 1131) with { WebhookMode = WebhookMode.PlayerPing });
        There(ToolsToReview.Tool("Cabinet Atlas") with { Kind = ToolKind.ListingOnly, Description = null });
        var page = Open();
        Assert.All(page.FindAll(".piu-lineboard .title"), title => Assert.Equal("false", title.GetAttribute("aria-expanded")));

        await Press(Row(page, "Step Stats").QuerySelector(".title")!);

        Assert.Equal(["true", "false"], page.FindAll(".piu-lineboard .title").Select(title => title.GetAttribute("aria-expanded")));
        Assert.StartsWith("Plans a set night. Link", Words(Row(page, "Step Stats").QuerySelector(".under")!));
        Assert.Equal("ban-maker", Pressable(Row(page, "Step Stats"), "Ban KAIJU7").GetAttribute("commandfor"));
        Assert.Contains("Delivery Player ping", Facts(Row(page, "Step Stats")));

        await Press(Row(page, "Cabinet Atlas").QuerySelector(".title")!);

        Assert.Equal(["false", "true"], page.FindAll(".piu-lineboard .title").Select(title => title.GetAttribute("aria-expanded")));
        Assert.StartsWith("Its maker hasn’t said what it does.", Words(Row(page, "Cabinet Atlas").QuerySelector(".under")!));
        Assert.DoesNotContain(Facts(Row(page, "Cabinet Atlas")), fact => fact.StartsWith("Delivery", StringComparison.Ordinal));

        await Press(Row(page, "Cabinet Atlas").QuerySelector(".title")!);

        Assert.Empty(page.FindAll(".piu-lineboard [aria-expanded=true]"));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-011")]
    public async Task BanAsksAndThenBothOfTheMakersRowsSaySo()
    {
        var stats = There(ToolsToReview.Tool("Combo Radar", 23) with { OwnerName = "PEPPERJACK" });
        There(ToolsToReview.Tool("test", 4) with { OwnerName = "PEPPERJACK", OwnerUserId = stats.OwnerUserId, AcceptsAllToolsShare = false });
        There(ToolsToReview.Tool("Step Stats", 1131));
        var page = Open();
        Assert.Empty(page.FindAll("dialog"));
        await Press(Row(page, "Combo Radar").QuerySelector(".title")!);

        Assert.Equal("Ban PEPPERJACK from making tools?", Words(page.Find("dialog h2")));
        Assert.Equal("Their tools can’t read anybody any more, from this moment, and they can’t make a new one until you lift this. Nothing is deleted: tools, keys, links and history stay as they are, and a listed tool stays listed.", Words(page.Find("dialog .body p")));
        Assert.Contains("Notes optional", Words(page.Find("dialog .body")));
        Assert.Contains("Kept with the ban. No page shows it.", Words(page.Find("dialog .body")));
        Assert.Empty(_sent);
        await Type(page.Find("dialog"), new string('x', 1001));
        Assert.True(Pressable(page.Find("dialog"), "Ban PEPPERJACK").HasAttribute("disabled"));

        await Type(page.Find("dialog"), "Ads on the site");
        await Press(Pressable(page.Find("dialog"), "Ban PEPPERJACK"));

        Assert.Equal([new BanToolMakerCommand(stats.OwnerUserId, "Ads on the site")], _sent);
        Assert.Equal([("PEPPERJACK can no longer make tools.", "ok")], Messages);
        Assert.Empty(page.FindAll("dialog"));
        Assert.Equal(["Tools that read everybody who shares with all: Step Stats", "Tools that read nobody: Combo Radar, test"], Lists(page));
        foreach (var tool in new[] { "Combo Radar", "test" })
        {
            Assert.StartsWith("Maker banned", Words(Row(page, tool).QuerySelector(".end")!));
            Assert.Equal("Lift ban Manage", Words(Row(page, tool).QuerySelector(".acts")!));
            Assert.Contains("Banned 7 Dec 2026 UTC", Facts(Row(page, tool)));
            Assert.DoesNotContain("Ban PEPPERJACK", Words(Row(page, tool)));
        }

        Assert.DoesNotContain("Ads on the site", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-013")]
    public async Task LiftBanActsAtOnce()
    {
        var radar = There(ToolsToReview.Tool("Combo Radar", 23) with { OwnerName = "PEPPERJACK" });
        Ban(radar.OwnerUserId);
        var page = Open();

        await Press(Pressable(Row(page, "Combo Radar"), "Lift ban"));

        Assert.Equal([new LiftToolMakerBanCommand(radar.OwnerUserId)], _sent);
        Assert.Equal([("PEPPERJACK can make tools again, and theirs read players again.", "ok")], Messages);
        Assert.Equal(["Tools that read everybody who shares with all: Combo Radar"], Lists(page));
        Assert.Equal("Manage", Words(Row(page, "Combo Radar").QuerySelector(".acts")!));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-009")]
    public void TheToolInTheAddressIsOpenAndTheScriptIsToldToShowIt()
    {
        There(ToolsToReview.Tool("Step Stats", 1131));
        var tally = There(ToolsToReview.Tool("Rival Tally", 1113));

        var page = Open($"/Admin/CommunityTools#{tally.Id}");

        Assert.Equal("true", Row(page, "Rival Tally").QuerySelector(".title")!.GetAttribute("aria-expanded"));
        Assert.Single(page.FindAll(".piu-lineboard [aria-expanded=true]"));
        Assert.Equal(["tool-review", tally.Id], Script.VerifyInvoke("start").Arguments);
        Assert.Equal(tally.Id.ToString(), Row(page, "Rival Tally").Id);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    [Trait("Verifies", "REVIEW-009")]
    public void WhatSomebodyTypedIsTextAndOnlyAWebAddressIsALink()
    {
        var tool = ToolsToReview.Waiting("<b>Set</b>") with { OwnerName = "<i>KAIJU7</i>", Description = "<script>alert(1)</script>", Url = "javascript:alert(1)", RepositoryUrl = "ftp://files.example/tool", RepositoryOwner = "tool" };
        There(tool);
        There(ToolsToReview.Tool("Arrow Postcards") with { Visibility = ToolVisibility.Rejected, RejectionReason = "<u>Say more.</u>" });

        var page = Open();

        Assert.Empty(page.FindAll("script, .ct-page b b, .ct-page i i, .ct-page u"));
        Assert.Contains("<script>alert(1)</script>", Words(Card(page, "<b>Set</b>")));
        Assert.Contains("You said <u>Say more.</u>", Facts(Row(page, "Arrow Postcards")));
        Assert.Equal(["Link javascript:alert(1)", "Source ftp://files.example/tool"], Facts(Card(page, "<b>Set</b>"))[..2]);
        Assert.All(page.FindAll(".fact a"), link => Assert.StartsWith("https://", link.GetAttribute("href")));
    }

    private sealed class Refused() : CommunityToolsException("That tool doesn't exist, or isn't yours.");
}
