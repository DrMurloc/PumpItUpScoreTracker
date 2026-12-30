using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class LinesTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task AFoldIsAsItWasLeftOnTheNextVisitAlsoOneThatStartsOpen(Engine engine)
    {
        await OpenAsync("Lines", engine);
        await FoldsAsync(imports: false, what: true);

        await PressFoldAsync("imports");
        await PressFoldAsync("what");
        await PressFoldAsync("who");
        await PressFoldAsync("where");
        await FoldsAsync(imports: true, what: false);
        await Page.ReloadAsync();
        await FoldsAsync(imports: true, what: false);
        await Expect(Box("where")).ToHaveJSPropertyAsync("open", true);
        await Expect(Box("who")).ToHaveJSPropertyAsync("open", false);

        await PressFoldAsync("imports");
        await Page.ReloadAsync();
        await FoldsAsync(imports: false, what: false);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task OnPaperEveryFoldIsOpenAndAfterItEachIsAsItWas(Engine engine)
    {
        await OpenAsync("Lines", engine);
        await PressFoldAsync("who");

        await Page.EvaluateAsync("dispatchEvent(new Event('beforeprint'))");
        foreach (var fold in new[] { "imports", "what", "who", "where" }) await Expect(Box(fold)).ToHaveJSPropertyAsync("open", true);
        await Page.EvaluateAsync("dispatchEvent(new Event('afterprint'))");
        await FoldsAsync(imports: false, what: true);
        await Expect(Box("who")).ToHaveJSPropertyAsync("open", true);
        await Expect(Box("where")).ToHaveJSPropertyAsync("open", false);

        await Page.ReloadAsync();
        await FoldsAsync(imports: false, what: true);
        await PressFoldAsync("where");
        await Expect(Box("who")).ToHaveJSPropertyAsync("open", false);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ANoticeClosedForGoodIsNeverSeenAgainAndTheFocusGoesToWhatFollows(Engine engine)
    {
        await OpenAsync("LiveLines", engine, before: page => page.AddInitScriptAsync("""
            const look = () => { if (document.getElementById('news')?.checkVisibility()) window.seen = true; requestAnimationFrame(look); };
            requestAnimationFrame(look);
            """));
        await Expect(Box("news")).ToBeVisibleAsync();
        await Expect(Box("more-news")).ToBeVisibleAsync();

        await Box("news").GetByRole(AriaRole.Button).FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("news")).ToBeHiddenAsync();
        Assert.True(await Page.EvaluateAsync<bool>("document.activeElement === document.querySelector('#more-news button')"));
        await Box("more-news").GetByRole(AriaRole.Button).ClickAsync();
        await Expect(Box("more-news")).ToBeHiddenAsync();

        await Page.ReloadAsync();
        await Expect(Box("total")).ToBeVisibleAsync();
        await FramesAsync(5);
        await Expect(Box("news")).ToBeHiddenAsync();
        Assert.False(await Page.EvaluateAsync<bool>("window.seen === true"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task AnotherFoldAndAnotherNoticeUnderTheSameTagAreAsTheyThemselvesWereLeft(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
        await PressFoldAsync("group");
        await Box("folder-news").GetByRole(AriaRole.Button).ClickAsync();
        await FolderAsync("S21", open: false, news: false);

        await PressAsync("other-folder");
        await FolderAsync("S22", open: true, news: true);
        await RedrawAsync();
        await FolderAsync("S22", open: true, news: true);
        await Expect(Page.Locator("#group > .inside")).ToHaveTextAsync("The charts of S22");

        await PressAsync("other-folder");
        await FolderAsync("S21", open: false, news: false);
        await RedrawAsync();
        await FolderAsync("S21", open: false, news: false);
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [InlineData(Engine.Chrome)]
    public async Task ATimeKeepsItsWordsThroughRedrawsAndFollowsAnotherMoment(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
        await Expect(Box("played")).ToHaveTextAsync("3 h ago");
        await RedrawAsync();
        await Expect(Box("played")).ToHaveTextAsync("3 h ago");

        await PressAsync("another");
        await Expect(Box("played")).ToHaveTextAsync("5 h ago");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ANumberCountsOnceFromWhatItWasToWhatItIs(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
        await Page.EvaluateAsync("""
            () => {
              const frames = []; let now = 1000;
              performance.now = () => now;
              window.requestAnimationFrame = each => frames.push(each);
              window.pass = ms => { now += ms; frames.splice(0).forEach(each => each(now)); };
            }
            """);
        var number = Page.Locator("#total [data-count-from]");

        await PressAsync("import");
        await Expect(number).ToHaveTextAsync("17,701");
        await Page.EvaluateAsync("pass(200)");
        Assert.InRange(int.Parse((await number.InnerTextAsync()).Replace(",", "")), 17_702, 18_736);
        await Page.EvaluateAsync("pass(300)");

        await Expect(number).ToHaveTextAsync("18,737");
        await RedrawAsync();
        await Page.EvaluateAsync("pass(1000)");
        await Expect(number).ToHaveTextAsync("18,737");
        await Expect(Page.Locator("#total .n > .piu-hide")).ToHaveTextAsync("18,737.55");

        await Page.ReloadAsync();
        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await Page.EvaluateAsync("""
            () => new MutationObserver(all => all.forEach(each => { if (each.type === 'characterData' && each.target.parentElement.closest('#total')) window.moved = true; }))
              .observe(document, { subtree: true, characterData: true })
            """);
        await PressAsync("import");
        await Expect(number).ToHaveTextAsync("18,737");
        Assert.False(await Page.EvaluateAsync<bool>("window.moved === true"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task AHiddenSecretIsCopiedWithoutEverBeingOnTheScreen(Engine engine)
    {
        await OpenAsync("LiveLines", engine, ownClipboard: true);
        await Page.EvaluateAsync("""
            () => { const real = window.setTimeout; window.setTimeout = (what, ms, ...more) => ms === 2000 ? 0 : real(what, ms, ...more); }
            """);
        await Page.EvaluateAsync("""
            secret => new MutationObserver(() => { if (document.body.innerText.includes(secret)) window.shown = true; }).observe(document, { subtree: true, childList: true, characterData: true })
            """, Lines.Secret);

        await Box("token").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Copy" }).ClickAsync();
        await Expect(Page.Locator(".piu-tip[data-said]:popover-open")).ToHaveTextAsync("Copied");

        Assert.False(await Page.EvaluateAsync<bool>("window.shown === true"));
        await Page.WaitForFunctionAsync("secret => !document.documentElement.outerHTML.includes(secret)", Lines.Secret);
        await ClipboardHasAsync(engine, Lines.Secret);

        await Box("token").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Show" }).ClickAsync();
        await Expect(Box("token").Locator("pre")).ToHaveTextAsync(Lines.Secret);
    }

    private async Task ClipboardHasAsync(Engine engine, string words)
    {
        if (engine != Engine.Chrome) return;
        await Page.Context.GrantPermissionsAsync(["clipboard-read"]);
        Assert.Equal(words, await Page.EvaluateAsync<string>("navigator.clipboard.readText()").WaitAsync(LongerThanItEverTakes));
    }

    private Task PressFoldAsync(string id) => Page.Locator($"#{id} > summary").ClickAsync();

    private async Task FoldsAsync(bool imports, bool what)
    {
        await Expect(Box("imports")).ToHaveJSPropertyAsync("open", imports);
        await Expect(Box("what")).ToHaveJSPropertyAsync("open", what);
    }

    private async Task FolderAsync(string folder, bool open, bool news)
    {
        await Expect(Page.Locator("#group > summary")).ToHaveTextAsync($"{folder} Hard");
        await Expect(Box("group")).ToHaveJSPropertyAsync("open", open);
        await Expect(Box("folder-news")).ToContainTextAsync($"{folder} has a new chart.");
        await Expect(Box("folder-news")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = news });
    }
}
