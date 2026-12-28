using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class LeadingOnTests : ToolPageTestBase
{
    private const string Focuses = "Blazor._internal.domWrapper.focus";

    private static readonly string Keys = $"{Address}/api?new";
    private static readonly string Links = $"{Address}/players?new";
    private static readonly string Deliveries = $"{Address}/webhooks?new";
    private static readonly string Directory = $"{Address}?new#directory";

    private static readonly Guid New = Guid.Parse("5b8e2c74-19d3-4f6a-a0b7-3c6d9e1f2a48");

    private static string[] WayOn(IRenderedFragment page) => page.FindAll(".tp-onward a").Select(link => $"{link.TextContent.Trim()} {link.GetAttribute("href")}").ToArray();

    private static Task TurnAsync<TPage>(IRenderedComponent<TPage> page, string address) where TPage : ComponentBase =>
        page.InvokeAsync(() => page.FindComponent<ToolPage>().Instance.Turn($"http://localhost{address}"));

    private async Task<IRenderedComponent<ConsoleApi>> WithAKeyNotYetSavedAsync(string address)
    {
        var tool = new MadeUpTool();
        ThereIs(tool);
        Mediator.Setup(m => m.Send(It.IsAny<CreateToolApiKeyCommand>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            ThereIs(tool.WithNewKey(New, "nightly-sync", "bc62", null));
            return Task.FromResult(new MintedApiKey(New, "piu_scores_live_made-up-bc62", null));
        });
        var page = Open<ConsoleApi>(address);
        await page.Find(".tk-new input").ChangeAsync(new ChangeEventArgs { Value = "nightly-sync" });
        await page.Find(".tk-new .piu-actions button").ClickAsync(new MouseEventArgs());
        return page;
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-008")]
    [InlineData(0, "Next, the key it asks with.")]
    [InlineData(1, "It can already read the 1 player who shares with all tools. Next, the key it asks with.")]
    [InlineData(1116, "It can already read the 1,116 players who share with all tools. Next, the key it asks with.")]
    public void ANewToolSaysThatItExistsAndWhomItReadsAndIsNotLedOnWithoutAKey(int players, string words)
    {
        ThereIs(new MadeUpTool().With(t => t with { ConnectedPlayers = players }));

        var page = Open<ConsoleApi>(Keys);

        Assert.Equal(("Arrow Almanac is registered", words), (Text(page, ".tp-born b"), Text(page, ".tp-born p")));
        Assert.Empty(WayOn(page));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-028")]
    public async Task OnlyTheKeyThatWasKeptLeadsOn()
    {
        var page = await WithAKeyNotYetSavedAsync(Keys);
        Assert.Empty(page.FindAll(".tp-born"));
        Assert.Empty(WayOn(page));
        Assert.Equal(Keys, page.Find("#leave-the-key [data-to-key]").GetAttribute("href"));
        var focused = JSInterop.Invocations[Focuses].Count;

        await page.FindAll(".tk-once button").Single(button => button.TextContent.Trim() == "I’ve saved it").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { $"That’s all for now {Address}", $"Next: let players in {Links}" }, WayOn(page));
        Assert.Equal("The rest is optional. Every line can be drawn later, right here.", Text(page, ".tp-onward p"));
        Assert.Equal(focused + 1, JSInterop.Invocations[Focuses].Count);
    }

    [Fact]
    public async Task ANewKeyTakesTheNoticesPlaceEvenWhenThePageCannotBeReadAgain()
    {
        ThereIs(new MadeUpTool());
        Mediator.Setup(m => m.Send(It.IsAny<CreateToolApiKeyCommand>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            Mediator.Setup(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("No server"));
            return Task.FromResult(new MintedApiKey(New, "piu_scores_live_made-up-bc62", null));
        });
        var page = Open<ConsoleApi>(Keys);

        await page.Find(".tk-new input").ChangeAsync(new ChangeEventArgs { Value = "nightly-sync" });
        await page.Find(".tk-new .piu-actions button").ClickAsync(new MouseEventArgs());

        Assert.Single(page.FindAll(".tk-once"));
        Assert.Empty(page.FindAll(".tp-born"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public async Task FromAnotherLineTheWayBackIsToTheKeysThemselves()
    {
        var page = await WithAKeyNotYetSavedAsync(Keys);

        await TurnAsync(page, $"{Address}/players");

        Assert.Equal($"{Address}/api", page.Find("#leave-the-key [data-to-key]").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-028")]
    public async Task EachJobLeadsToTheNextAndTheDirectoryIsTheLast()
    {
        ThereIs(new MadeUpTool().WithKey());

        var page = Open<ConsoleApi>(Keys);
        Assert.Equal(new[] { $"That’s all for now {Address}", $"Next: let players in {Links}" }, WayOn(page));

        await TurnAsync(page, Links);
        Assert.Equal(new[] { $"That’s all for now {Address}", $"Next: hear about new scores {Deliveries}" }, WayOn(page));

        await TurnAsync(page, Deliveries);
        Assert.Equal(new[] { $"That’s all for now {Address}", $"Next: the directory {Directory}" }, WayOn(page));

        await TurnAsync(page, Directory);
        Assert.Equal("What the directory shows", Text(page, ".shows h2"));
        Assert.Empty(WayOn(page));
        Assert.Empty(page.FindAll(".tp-born"));
        Assert.Empty(JSInterop.Invocations[Focuses]);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-028")]
    [InlineData("/api")]
    [InlineData("/players")]
    [InlineData("/webhooks")]
    [InlineData("#directory")]
    public void OnALaterVisitTheSameLinesLeadNowhere(string line)
    {
        ThereIs(new MadeUpTool().WithKey());

        var page = Open<ConsoleTool>($"{Address}{line}");

        Assert.Empty(WayOn(page));
        Assert.Empty(page.FindAll(".tp-born"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public void ANewSiteSaysThatItExistsAtItsDirectoryLine()
    {
        ThereIs(new MadeUpTool().OnlyASite());
        Assert.Equal("Pad Finder is registered", Text(Open<ConsoleTool>(Directory), ".tp-born"));
        Assert.Empty(Open<ConsoleTool>($"{Address}#directory").FindAll(".tp-born"));

        ThereIs(new MadeUpTool().OnlyASite().TurnedDown());
        Assert.Empty(Open<ConsoleTool>(Directory).FindAll(".tp-born"));
    }

    [Fact]
    public void ANameIsTextAndNeverMarkup()
    {
        ThereIs(new MadeUpTool().With(t => t with { Name = "<img src=x onerror=alert(1)>" }));

        var page = Open<ConsoleApi>(Keys);

        Assert.Equal("<img src=x onerror=alert(1)> is registered", Text(page, ".tp-born b"));
        Assert.Empty(page.FindAll("img[src=x]"));
    }
}
