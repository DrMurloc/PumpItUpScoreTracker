using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

[Collection("Storybook")]
public sealed class LinesTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFoldIsAsItWasLeftOnTheNextVisitAlsoOneThatStartsOpen(Engine engine)
    {
        await OpenAsync("Lines", engine);
        await FoldsAsync(imports: false, what: true);

        await PressFoldAsync("imports");
        await PressFoldAsync("what");
        await FoldsAsync(imports: true, what: false);
        await Page.ReloadAsync();
        await FoldsAsync(imports: true, what: false);

        await PressFoldAsync("imports");
        await Page.ReloadAsync();
        await FoldsAsync(imports: false, what: false);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task FoldsThatTakeTurnsStillDoOnTheNextVisit(Engine engine)
    {
        await OpenAsync("Lines", engine);
        await PressFoldAsync("who");
        await PressFoldAsync("where");
        await Expect(Box("who")).Not.ToHaveJSPropertyAsync("open", true);
        await Expect(Box("where")).ToHaveJSPropertyAsync("open", true);

        await Page.ReloadAsync();
        await Expect(Box("where")).ToHaveJSPropertyAsync("open", true);
        await Expect(Box("who")).ToHaveJSPropertyAsync("open", false);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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
    [InlineData(Engine.Safari)]
    public async Task AFoldStaysOpenThroughRedrawsAndIsHeardOnce(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
        await Expect(Box("asked")).ToHaveTextAsync("asked 0");
        await PressFoldAsync("imports");
        await Expect(Box("asked")).ToHaveTextAsync("asked 1");
        await TicksAsync(3);
        await Expect(Box("imports")).ToHaveJSPropertyAsync("open", true);

        await PressFoldAsync("imports");
        await PressFoldAsync("imports");
        await TicksAsync(2);
        await Expect(Box("asked")).ToHaveTextAsync("asked 1");
    }

    [Theory]
    [InlineData("Lines", Engine.Chrome)]
    [InlineData("Lines", Engine.Safari)]
    [InlineData("LiveLines", Engine.Chrome)]
    [InlineData("LiveLines", Engine.Safari)]
    public async Task ANoticeClosedForGoodIsNeverSeenAgainAndTheFocusGoesToWhatFollows(string what, Engine engine)
    {
        await OpenAsync(what, engine, before: page => page.AddInitScriptAsync("""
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
    [InlineData(Engine.Safari)]
    public async Task AnotherFoldAndAnotherNoticeUnderTheSameTagAreAsTheyThemselvesWereLeft(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
        await PressFoldAsync("group");
        await Box("folder-news").GetByRole(AriaRole.Button).ClickAsync();
        await FolderAsync("S21", open: false, news: false);

        await PressAsync("other-folder");
        await FolderAsync("S22", open: true, news: true);
        await Expect(Page.Locator("#group > .inside")).ToHaveTextAsync("The charts of S22");

        await PressAsync("other-folder");
        await FolderAsync("S21", open: false, news: false);
        await TicksAsync(2);
        await FolderAsync("S21", open: false, news: false);
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATimeKeepsItsWordsThroughRedrawsAndFollowsAnotherMoment(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
        await Expect(Box("played")).ToHaveTextAsync("3 h ago");
        await TicksAsync(2);
        await Expect(Box("played")).ToHaveTextAsync("3 h ago");

        await PressAsync("another");
        await Expect(Box("played")).ToHaveTextAsync("5 h ago");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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
        await TicksAsync(2);
        await Page.EvaluateAsync("pass(1000)");
        await Expect(number).ToHaveTextAsync("18,737");
        await Expect(Page.Locator("#total .n > .piu-hide")).ToHaveTextAsync("18,737.55");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithLessMotionTheNumberIsThereAtOnce(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await Page.EvaluateAsync("""
            () => new MutationObserver(all => all.forEach(each => { if (each.type === 'characterData' && each.target.parentElement.closest('#total')) window.moved = true; }))
              .observe(document, { subtree: true, characterData: true })
            """);

        await PressAsync("import");

        await Expect(Page.Locator("#total [data-count-from]")).ToHaveTextAsync("18,737");
        Assert.False(await Page.EvaluateAsync<bool>("window.moved === true"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AHiddenSecretIsCopiedWithoutEverBeingOnTheScreen(Engine engine)
    {
        await OpenAsync("LiveLines", engine);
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

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFactIsCopiedAndItsButtonSaysSoWithoutChangingItsSize(Engine engine)
    {
        await OpenAsync("Lines", engine, before: page => page.Clock.InstallAsync());
        await Page.Clock.PauseAtAsync(DateTime.UtcNow.AddHours(1));
        var button = Box("facts").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Copy tool id" });
        var (rest, done) = (button.Locator("svg:not([data-tick])"), button.Locator("svg[data-tick]"));
        await Expect(done).ToBeHiddenAsync();
        var size = await button.BoundingBoxAsync();

        await button.ClickAsync();

        await Expect(done).ToBeVisibleAsync();
        await Expect(rest).ToBeHiddenAsync();
        await Page.Clock.RunForAsync(1_000);
        await Expect(done).ToBeVisibleAsync();
        await Expect(Page.Locator("body > .piu-hide[role=status]")).ToHaveTextAsync("Copied");
        Assert.Equal((size!.Width, size.Height), ((await button.BoundingBoxAsync())!.Width, (await button.BoundingBoxAsync())!.Height));
        await ClipboardHasAsync(engine, "7c41e0aa");
        await Page.Clock.RunForAsync(1_000);
        await Expect(done).ToBeHiddenAsync();
        await Expect(rest).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALineMakesRoomWhenItsWordsGetLonger(Engine engine)
    {
        await OpenAsync("LiveLines", engine);

        await PressAsync("longer");

        await Expect(Box("facts").Locator("dt")).ToHaveTextAsync("The number of your tool");
        await Expect(Box("head").Locator(".no")).ToHaveTextAsync("1204");
        Assert.Empty(await Page.EvaluateAsync<string[]>("""
            () => {
              const parts = [...document.querySelectorAll('#facts *, #head *')], sizes = () => parts.map(part => { const at = part.getBoundingClientRect(); return `${at.width.toFixed()} by ${at.height.toFixed()}`; });
              const now = sizes(); document.body.style.display = 'none'; document.body.getBoundingClientRect(); document.body.style.display = '';
              const afresh = sizes(); return parts.map((part, i) => now[i] === afresh[i] ? '' : `${now[i]}, and ${afresh[i]} drawn afresh: ${part.outerHTML}`).filter(Boolean);
            }
            """));
    }

    private async Task ClipboardHasAsync(Engine engine, string words)
    {
        if (engine != Engine.Chrome) return;
        await Page.Context.GrantPermissionsAsync(["clipboard-read"]);
        Assert.Equal(words, await Page.EvaluateAsync<string>("navigator.clipboard.readText()"));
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

    private async Task TicksAsync(int many) =>
        await Page.WaitForFunctionAsync("until => +document.querySelector('#ticks').textContent >= until", int.Parse(await Box("ticks").InnerTextAsync()) + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
}
