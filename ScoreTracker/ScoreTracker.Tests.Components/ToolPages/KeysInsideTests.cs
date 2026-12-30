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

public sealed class KeysInsideTests : ToolPageTestBase
{
    private const string Whole = "piu_scores_live_made-up-made-up-made-up-bc62";
    private const string BothPlacesTaken = "A tool can have two live keys, and both places are taken. Revoke one to make another: whatever uses that one is turned away until it has the new key.";

    private static readonly Guid New = Guid.Parse("5b8e2c74-19d3-4f6a-a0b7-3c6d9e1f2a48");
    private static readonly string Here = $"{Address}/api";

    private readonly List<IBaseRequest> _sent = new();

    private IRenderedComponent<ConsoleApi> OpenKeys(MadeUpTool tool, string? address = null)
    {
        ThereIs(tool);
        Mediator.Setup(m => m.Send(It.IsAny<CreateToolApiKeyCommand>(), It.IsAny<CancellationToken>()))
            .Returns((IRequest<MintedApiKey> asked, CancellationToken _) =>
            {
                var sent = (CreateToolApiKeyCommand)asked;
                _sent.Add(sent);
                ThereIs(tool.WithNewKey(New, sent.Name, Whole[^4..], sent.ExpiresAt));
                return Task.FromResult(new MintedApiKey(New, Whole, sent.ExpiresAt));
            });
        Mediator.Setup(m => m.Send(It.IsAny<RevokeToolApiKeyCommand>(), It.IsAny<CancellationToken>())).Callback((IRequest sent, CancellationToken _) =>
        {
            _sent.Add(sent);
            ThereIs(tool.WithoutKey(((RevokeToolApiKeyCommand)sent).KeyId));
        });
        return Open<ConsoleApi>(address ?? Here);
    }

    private static IElement Button(IRenderedFragment page, string words) => page.FindAll(".shows button").Single(button => button.TextContent.Trim() == words);

    private static async Task NameItAsync(IRenderedFragment page, string name) => await page.Find(".tk-new input").ChangeAsync(new ChangeEventArgs { Value = name });

    private static Task PickAsync(IRenderedFragment page, string life) => page.FindAll(".tk-new .piu-seg label").Single(label => label.TextContent.Trim() == life).QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = life });

    private static async Task MakeAsync(IRenderedFragment page, string name = "nightly-sync")
    {
        await NameItAsync(page, name);
        await Button(page, "Create key").ClickAsync(new MouseEventArgs());
    }

    private static Task TurnAsync(IRenderedFragment page, string address)
    {
        var shown = ((IRenderedComponent<ConsoleApi>)page).FindComponent<ToolPage>();
        return page.InvokeAsync(() => shown.Instance.Turn($"http://localhost{address}"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-018")]
    public void EveryKeySaysWhenItAskedWhenItEndsAndHowOftenItWasTurnedAway()
    {
        var page = OpenKeys(new MadeUpTool()
            .WithKey("my laptop", last4: "41ab")
            .WithKey("production", Now.AddMinutes(-4), Now.AddDays(9.5))
            .WithKey("old-laptop", Now.AddDays(-30), Now.AddDays(-1), "77c0")
            .Ran(ToolActivityKind.RateLimited, TimeSpan.FromHours(2), 41, "production").Ran(ToolActivityKind.RateLimited, TimeSpan.FromHours(25), 3, "my laptop"));

        Assert.Equal("Keys", page.Find(".tk-keys").GetAttribute("aria-label"));
        Assert.Equal(new[] { "my laptop …41ab", "production …9f3e", "old-laptop …77c0" }, Texts(page, ".tk-keys .title"));
        Assert.Equal(new[]
        {
            "Never used · Never expires",
            "Turned away 41 times in 24 hours: it asked more than 600 times in a minute. Last used 27 Dec 2026 UTC · Expires 6 Jan 2027 UTC",
            "Last used 27 Nov 2026 UTC · Expired 26 Dec 2026 UTC"
        }, Texts(page, ".tk-keys .note"));
        Assert.Equal(new[] { "Expires in 9 days", "Expired" }, Texts(page, ".tk-keys .piu-tag"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-019")]
    [InlineData(0, 0, "Create an API key Your tool sends it with everything it asks. You see it once.")]
    [InlineData(0, 1, "Create another key You see it once. Run both until you’ve swapped it over.")]
    [InlineData(1, 0, "Create another key You see it once. Run both until you’ve swapped it over.")]
    [InlineData(1, 2, "Create another key You see it once. Run both until you’ve swapped it over.")]
    [InlineData(2, 0, null)]
    [InlineData(2, 1, null)]
    public void WithTwoLiveKeysThereIsNoFormAndThePageSaysWhy(int live, int expired, string? form)
    {
        var tool = new MadeUpTool();
        for (var key = 0; key < live; key++) tool.WithKey($"live-{key}");
        for (var key = 0; key < expired; key++) tool.WithKey($"old-{key}", expires: Now);

        var page = OpenKeys(tool);

        Assert.Equal(form == null ? [] : [form], page.FindAll(".tk-new .piu-sectionhead").Select(_ => string.Join(" ", Texts(page, ".tk-new .piu-sectionhead :is(h3, .note)"))));
        Assert.Equal(form == null ? [BothPlacesTaken] : [], Texts(page, ".tp-none"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task AKeyNeedsANameAndGetsSixMonthsUnlessAnotherLifeIsPicked()
    {
        var page = OpenKeys(new MadeUpTool());
        Assert.Equal(new[] { "30 days", "90 days", "6 months", "1 year", "Never" }, Texts(page, ".tk-new .piu-seg label"));
        Assert.True(Button(page, "Create key").HasAttribute("disabled"));

        await NameItAsync(page, "   ");
        Assert.True(Button(page, "Create key").HasAttribute("disabled"));
        await NameItAsync(page, new string('a', 65));
        Assert.True(Button(page, "Create key").HasAttribute("disabled"));
        await MakeAsync(page, "  nightly-sync ");

        Assert.Equal(new[] { new CreateToolApiKeyCommand(Id, "nightly-sync", Now.AddDays(182)) }, _sent);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-020")]
    [InlineData("30 days", 30)]
    [InlineData("90 days", 90)]
    [InlineData("1 year", 365)]
    [InlineData("Never", null)]
    public async Task HowLongItLivesIsPickedAndNeverWarns(string life, int? days)
    {
        var page = OpenKeys(new MadeUpTool());
        Assert.Empty(page.FindAll(".tk-new .piu-notice"));

        await PickAsync(page, life);
        Assert.Equal(days == null ? ["“Never” means never"] : [], Texts(page, ".tk-new .piu-notice b"));
        await MakeAsync(page);

        Assert.Equal(new[] { new CreateToolApiKeyCommand(Id, "nightly-sync", days is { } some ? Now.AddDays(some) : null) }, _sent);
        Assert.Contains(days == null ? "It never expires." : "It stops on ", Text(page, ".tk-once > .quiet:last-child"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task ANewKeyStandsInTheFormsPlaceWithHowToSendIt()
    {
        var page = OpenKeys(new MadeUpTool().WithKey());

        await MakeAsync(page);

        Assert.Empty(page.FindAll(".tk-new, .tp-none"));
        Assert.Equal(new[] { "Copy your key now", "Send it like this" }, Texts(page, ".tk-once figcaption > .label"));
        Assert.Equal(new[] { Whole, $"Authorization: Bearer {Whole}" }, Texts(page, ".tk-once pre"));
        Assert.Equal(new[] { Whole, $"Authorization: Bearer {Whole}" }, page.FindAll(".tk-once [data-copy]").Select(copy => copy.GetAttribute("data-copy")));
        Assert.Equal("This is the only time you’ll see it.", Text(page, ".tk-once .once p"));
        Assert.Equal("In Swagger: press Authorize and paste the key into toolKey — the key on its own, without the word Bearer. It stops on 27 Jun 2027 UTC. No email goes out when one expires — this page is the whole warning.", Text(page, ".tk-once > .quiet:last-child"));
        Assert.Equal(new[] { "nightly-sync …bc62", "production …9f3e" }, Texts(page, ".tk-keys .title"));
        Assert.Equal(("Not saved yet", "It’s shown until you say you have it"), (Text(page, $"[data-strand='key-{New}'] .now"), Text(page, $"[data-strand='key-{New}'] .note")));
        Assert.Single(JSInterop.Invocations["Blazor._internal.domWrapper.focus"]);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task ANewKeyIsStillThereAfterALookAtAnotherLineAndGoneOnceItIsSaved()
    {
        var page = OpenKeys(new MadeUpTool());
        await MakeAsync(page);

        await TurnAsync(page, $"{Address}/players");
        Assert.DoesNotContain(Whole, page.Markup);
        Assert.Equal("Not saved yet", Text(page, $"[data-strand='key-{New}'] .now"));
        await TurnAsync(page, Here);
        Assert.Equal(Whole, Texts(page, ".tk-once pre")[0]);
        Assert.Single(JSInterop.Invocations["Blazor._internal.domWrapper.focus"]);

        await Button(page, "I’ve saved it").ClickAsync(new MouseEventArgs());

        Assert.DoesNotContain(Whole, page.Markup);
        Assert.Null(page.FindComponent<ToolPage>().Instance.NewKey);
        Assert.Equal("Never used", Text(page, $"[data-strand='key-{New}'] .now"));
        Assert.Equal("Create another key", Text(page, ".tk-new h3"));
        Assert.Equal("", page.Find(".tk-new input").GetAttribute("value") ?? "");
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task OnlyWhileANewKeyIsNotSavedDoesLeavingTheToolAsk()
    {
        var page = OpenKeys(new MadeUpTool());
        Assert.Empty(page.FindAll("#leave-the-key"));
        Assert.Empty(WhileAKeyIsNotSaved.Invocations);

        await MakeAsync(page);
        Assert.Equal(new object[] { "leave-the-key", Address }, WhileAKeyIsNotSaved.VerifyInvoke("start").Arguments);
        Assert.Equal("Leave without this key? You haven’t said that you have it. It can’t be shown again, so you’d have to make a new one.", $"{Text(page, "#leave-the-key h2")} {Text(page, "#leave-the-key .tp-reads")}");
        Assert.Equal(Here, page.Find("#leave-the-key [data-to-key]").GetAttribute("href"));
        page.HasWhatItsScriptLooksFor("#leave-the-key [data-gives-up][data-local]");

        await Button(page, "I’ve saved it").ClickAsync(new MouseEventArgs());
        Assert.Empty(page.FindAll("#leave-the-key"));
        WhileAKeyIsNotSaved.VerifyInvoke("stop");
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task ANewKeyIsInNothingButItsOwnBox()
    {
        var page = OpenKeys(new MadeUpTool());
        await MakeAsync(page);

        Assert.All(page.FindAll("*").Where(element => element.Children.Length == 0 && element.OuterHtml.Contains(Whole)), element => Assert.NotNull(element.Closest(".tk-once[data-clarity-mask=true]")));
        Assert.DoesNotContain(Whole, Nav.Uri);
        Assert.DoesNotContain(Whole, string.Concat(JSInterop.Invocations.Concat(Script.Invocations).Concat(WhileAKeyIsNotSaved.Invocations).SelectMany(call => call.Arguments).Select(given => given?.ToString())));
        Assert.Empty(JSInterop.Messages());
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-019")]
    public async Task ARefusedKeySaysWhyAndThePageReadsItselfAgain()
    {
        var tool = new MadeUpTool().WithKey();
        var page = OpenKeys(tool);
        Mediator.Setup(m => m.Send(It.IsAny<CreateToolApiKeyCommand>(), It.IsAny<CancellationToken>())).Callback(() => ThereIs(tool.WithKey("from another tab"))).ThrowsAsync(new Refused("A tool can have 2 keys live at once."));

        await MakeAsync(page);

        Assert.Equal("A tool can have 2 keys live at once.", Assert.Single(JSInterop.Messages()).Words);
        Assert.Equal(BothPlacesTaken, Text(page, ".tp-none"));
        Assert.Empty(page.FindAll(".tk-once"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task AKeyThatWasMadeIsShownEvenWhenThePageCannotBeReadAgain()
    {
        var page = OpenKeys(new MadeUpTool());
        Mediator.Setup(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("No server"));

        await MakeAsync(page);

        Assert.Equal(Whole, Texts(page, ".tk-once pre")[0]);
        Assert.Single(_sent);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-021")]
    public async Task RevokeAsksOnTheSpotAndOnlyThenRevokes()
    {
        var page = OpenKeys(new MadeUpTool().WithNewKey(New, "nightly-sync", "bc62", null).WithKey());
        Assert.Equal(new[] { "Revoke nightly-sync?", "Revoke production?" }, Texts(page, ".tk-keys .ask .words > b:first-child"));
        Assert.Equal("Anything still using this key starts getting 401 the moment you confirm, and it cannot be un-revoked — you would create a new one.", Texts(page, ".tk-keys .ask small")[0]);
        Assert.Equal(("Keep it", "Revoke key"), (Texts(page, ".tk-keys [data-no]")[0], Texts(page, ".tk-keys [data-yes] .yes")[0]));
        Assert.Empty(_sent);

        await page.Find(".tk-keys [data-yes]").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { new RevokeToolApiKeyCommand(Id, New) }, _sent);
        Assert.Equal(new[] { "production …9f3e" }, Texts(page, ".tk-keys .title"));
        Assert.Empty(page.FindAll($"[data-strand='key-{New}']"));
        Assert.Empty(page.FindAll(".tp-none"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-021")]
    public async Task ANewKeyThatIsRevokedIsNotKeptOnThePage()
    {
        var page = OpenKeys(new MadeUpTool());
        await MakeAsync(page);

        await page.Find(".tk-keys [data-yes]").ClickAsync(new MouseEventArgs());

        Assert.DoesNotContain(Whole, page.Markup);
        Assert.Equal("Create an API key", Text(page, ".tk-new h3"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-021")]
    public async Task ARevokeThatDoesNotGetThroughSaysSoAndKeepsTheKey()
    {
        var page = OpenKeys(new MadeUpTool().WithKey());
        Mediator.Setup(m => m.Send(It.IsAny<RevokeToolApiKeyCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("No server"));

        await page.Find(".tk-keys [data-yes]").ClickAsync(new MouseEventArgs());

        Assert.StartsWith("failed", page.Find(".tk-keys .piu-confirm").GetAttribute("data-answer"));
        Assert.Equal(new[] { "production …9f3e" }, Texts(page, ".tk-keys .title"));
        Assert.DoesNotContain("No server", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-024")]
    public void BesideTheKeysStandsTheSampleThatAsksWithTheNewestOne()
    {
        var page = OpenKeys(new MadeUpTool().WithKey("my laptop", last4: "41ab").WithKey());

        Assert.Equal(("Ask from your code", "Your players, then their best scores"), (Text(page, ".tk-sample h3"), Text(page, ".tk-sample figcaption > .label")));
        Assert.Contains("new(\"Bearer\", \"piu_scores_live_…41ab\")", page.Find(".tk-sample pre").TextContent);
        Assert.Contains("BaseAddress = new(\"http://localhost/\")", page.Find(".tk-sample pre").TextContent);
        Assert.Equal("The key in it is cut short: put your whole one there.", Text(page, ".tk-sample > .quiet"));
        Assert.Equal(new[] { "/swagger", $"{Address}/code", "https://discord.gg/AvS5PxnvSN" }, page.FindAll(".tk-help a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public void AListingOnlyToolHasNoKeys()
    {
        var page = OpenKeys(new MadeUpTool().OnlyASite());

        Assert.Equal("Nothing runs here", Text(page, ".shows h2"));
        Assert.Empty(page.FindAll(".tk-new, .tk-sample"));
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhileTheToggleIsOffTheKeysAreTheSectionOfToday(FeatureState state)
    {
        Toggles.Set(FeatureToggle.CommunityToolsPages, state);
        var tool = new MadeUpTool().WithKey();
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { tool.Page().Tool });
        Mediator.Setup(m => m.Send(It.IsAny<GetToolApiKeysQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(tool.Page().Keys);

        var page = OpenKeys(tool);

        Assert.Empty(page.FindAll(".ct-page"));
        Assert.Equal(new[] { "production" }, Texts(page, ".ct-section .olb-rank-card b"));
        Mediator.Verify(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class Refused(string words) : CommunityToolsException(words);
}
