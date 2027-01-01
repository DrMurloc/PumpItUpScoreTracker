using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public abstract class PanelTestBase(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    protected const string Here = "/TierLists/Single/21?mix=phoenix-2";

    protected readonly string HereAlone = $"{Here}&run={Guid.NewGuid():N}";

    private const double HalfAPixel = 0.5;

    private readonly List<string> _broken = [];
    private IPage _page = null!;
    private bool _isPhone;

    private const string Nobody = "[]";

    protected string People { get; set; } = Nobody;

    protected IPage Page => _page;

    protected ILocator Surface => _page.Locator(_isPhone ? "[data-panel=sheet]" : "[data-panel=bar]");

    protected ILocator Menu => _page.Locator(_isPhone ? "[data-panel=open]" : "[data-panel=menu]");

    protected ILocator Panel => _page.Locator(_isPhone ? "[data-panel=sheet]" : "[data-panel=panel]");

    protected ILocator Back => Panel.Locator("[data-panel=back]");

    protected ILocator Box => Surface.Locator("[data-panel=box] input");

    protected ILocator Mix => _page.Locator("[data-panel=mix]");

    protected ILocator Mixes => _page.Locator("[data-panel=mixes]");

    protected ILocator Rows => Panel.Locator("[data-panel=list] [role=option]:visible");

    protected ILocator Marked => Panel.Locator("[role=option][aria-selected=true]");

    protected ILocator Lit => Panel.Locator("[data-panel=pages] [data-lit]");

    protected ILocator RecentPages => _page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Recent pages" }).GetByRole(AriaRole.Option);

    protected ILocator RecentFolders => _page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = "Recent folders" }).GetByRole(AriaRole.Option);

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _page.CloseAsync();
        Assert.Empty(_broken);
    }

    protected async Task OpenAsync(string address = Here, Engine engine = Engine.Chrome, int width = 1280, bool runsScripts = true,
        ReducedMotion motion = ReducedMotion.NoPreference, Uri? through = null, Func<IPage, Task>? before = null)
    {
        _isPhone = width < 960;
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = 800 }, HasTouch = _isPhone, JavaScriptEnabled = runsScripts, ReducedMotion = motion,
            BaseURL = through?.ToString()
        }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        if (People != Nobody) await AnswerForPeopleAsync();
        if (before != null) await before(_page);
        await _page.GotoAsync(address);
    }

    protected Task AnswerForPeopleAsync() => _page.RouteAsync("**/Search/People/**", route => People.Length == 0 ? route.AbortAsync()
        : route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = People }));

    protected async Task OpenWithoutPopoversAsync(string address, Engine engine, int width)
    {
        await OpenAsync(address, engine, width);
        await Page.RouteAsync("**/*", async route =>
        {
            if (route.Request.ResourceType is not ("document" or "stylesheet" or "script") || !route.Request.Url.StartsWith("http://127.0.0.1", StringComparison.Ordinal))
            {
                await route.FallbackAsync();
                return;
            }

            var answer = await route.FetchAsync();
            var body = (await answer.TextAsync()).Replace(":popover-open", ":nobody-knows-this").Replace("[popover]", "[data-popover]")
                .Replace(" popover=", " data-popover=").Replace(" popover ", " data-popover ");
            await route.FulfillAsync(new RouteFulfillOptions { Response = answer, Body = body });
        });
        await Page.GotoAsync(address);
    }

    protected void ForgiveTheLibrary()
    {
        _broken.RemoveAll(error => error.Contains("overlays.js") || error.Contains("piu.js"));
    }

    protected async Task TypeAsync(string text)
    {
        await Box.ClickAsync();
        await Box.FillAsync(text);
        await Expect(Panel.Locator("[data-panel=found] .sh-wait")).ToHaveCountAsync(0);
    }

    protected Task LetTheCountThroughAsync() => _page.UnrouteAllAsync();

    protected EndedSearch[] Ended() => MadeUpSite.EndedSearches.Where(search => search.SentFrom.EndsWith(HereAlone, StringComparison.Ordinal)).ToArray();

    protected async Task ExpectEndedAsync(params string[] searches)
    {
        for (var until = DateTime.UtcNow + StorybookFixture.LongerThanItEverTakes; Ended().Length < searches.Length && DateTime.UtcNow < until;) await Task.Delay(20);
        await FramesAsync(5);
        Assert.Equal(searches, Ended().Select(search => search.Sent));
    }

    protected Task FramesAsync(int many) => _page.EvaluateAsync("async many => { while (many--) await new Promise(requestAnimationFrame); }", many);

    protected static async Task<string[]> WordsOf(ILocator rows, string part = ":is([data-part=name], .piu-player > .name)")
    {
        return (await rows.Locator(part).AllInnerTextsAsync()).Select(text => text.Trim()).ToArray();
    }

    protected async Task ExpectOpenAsync()
    {
        await Expect(Panel).ToBeVisibleAsync();
        await Expect(Box).ToBeFocusedAsync();
        await Expect(Box).ToHaveValueAsync("");
        await Expect(Menu).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Box).ToHaveAttributeAsync("aria-expanded", "true");
    }

    protected Task UntilTheImportsNoteHasPushedTheRowsDownAsync() => Expect(Panel.Locator("[data-panel=import-offline]")).ToBeVisibleAsync();

    protected async Task ExpectClosedAsync()
    {
        await Expect(Panel).ToBeHiddenAsync();
        await Expect(Menu).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(Box).ToHaveAttributeAsync("aria-expanded", "false");
    }

    protected Task ExpectAddressAsync(string address)
    {
        return Expect(_page).ToHaveURLAsync(new Regex($"{Regex.Escape(address)}$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    protected async Task ExpectNothingCutOffAsync()
    {
        Assert.Empty(await _page.EvaluateAsync<string[]>("""
            () => {
                const seen = [...document.querySelectorAll(':is([data-panel=bar], [data-panel=sheet], [data-panel=slots]) :is(.sh-title, .sh-title > *, .sh-where, .sh-say, .sh-line > p, .sh-who, .sh-note, .sh-wrong, h3, h4, [data-entry], .piu-btn, input, [data-panel=slot] > span, [data-panel=open] > span)')].filter(e => e.checkVisibility());
                const panel = '[data-panel=panel]:popover-open, [data-panel=sheet]:popover-open';
                const ends = document.querySelector(panel)?.getBoundingClientRect();
                const wide = document.createElement('canvas').getContext('2d');
                return seen.flatMap(e => {
                    const at = e.getBoundingClientRect(), found = [];
                    if (getComputedStyle(e).display !== 'inline' && (e.scrollWidth > e.clientWidth + 1 || !e.matches('.piu-btn') && e.scrollHeight > e.clientHeight + 3)) found.push(`is cut: ${e.scrollWidth} by ${e.scrollHeight} in ${e.clientWidth} by ${e.clientHeight}`);
                    if (e.closest(panel) && at.right > ends.right || at.right > innerWidth) found.push('sticks out');
                    wide.font = getComputedStyle(e).font;
                    if (e.matches('input') && !e.value && wide.measureText(e.placeholder).width > e.clientWidth) found.push('has no room for its words');
                    return found.map(what => `${e.textContent.trim() || e.placeholder} ${what}`);
                }).concat(document.documentElement.scrollWidth > innerWidth ? ['the page scrolls sideways'] : []);
            }
            """));
    }

    protected static void AssertSamePlaces(double[] expected, double[] actual)
    {
        Assert.Equal(expected.Length, actual.Length);
        Assert.All(expected.Zip(actual), place => Assert.Equal(place.First, place.Second, HalfAPixel));
    }

    protected static async Task<string[]> BallsAsync(ILocator row, string which = "")
    {
        return await row.Locator($".sh-ball{which} [data-instead]").EvaluateAllAsync<string[]>("balls => balls.map(ball => ball.textContent)");
    }
}
