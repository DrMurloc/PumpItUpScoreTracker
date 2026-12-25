using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public abstract class PanelTestBase(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    protected const string Here = "/TierLists/Single/21?mix=phoenix-2";

    private readonly List<string> _broken = [];
    private IPage _page = null!;

    protected string People { get; set; } = "[]";

    protected IPage Page => _page;

    protected ILocator Menu => _page.Locator("[data-panel=menu]");

    protected ILocator Panel => _page.Locator("[data-panel=panel]");

    protected ILocator Box => _page.Locator("[data-panel=box] input");

    protected ILocator Mix => _page.Locator("[data-panel=mix]");

    protected ILocator Mixes => _page.Locator("[data-panel=mixes]");

    protected ILocator Rows => _page.Locator("[data-panel=list] [role=option]:visible");

    protected ILocator Marked => _page.Locator("[role=option][aria-selected=true]");

    protected ILocator Lit => _page.Locator("[data-panel=pages] [data-lit]");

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
        ReducedMotion motion = ReducedMotion.NoPreference)
    {
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = 800 }, JavaScriptEnabled = runsScripts, ReducedMotion = motion
        }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.RouteAsync("**/Search/People/**", route => People.Length == 0 ? route.AbortAsync()
            : route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = People }));
        await _page.GotoAsync(address);
    }

    protected async Task TypeAsync(string text)
    {
        await Box.ClickAsync();
        await Box.FillAsync(text);
        await Expect(_page.Locator("[data-panel=found] .sh-wait")).ToHaveCountAsync(0);
    }

    protected static async Task<string[]> WordsOf(ILocator rows, string part = "[data-part=name]")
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
                const seen = [...document.querySelectorAll('[data-panel=bar] :is(.sh-title, .sh-title > *, .sh-where, .sh-say, h3, h4, [data-entry], .piu-btn, input)')].filter(e => e.checkVisibility());
                const ends = document.querySelector('[data-panel=panel]').getBoundingClientRect();
                const wide = document.createElement('canvas').getContext('2d');
                return seen.flatMap(e => {
                    const at = e.getBoundingClientRect(), found = [];
                    if (getComputedStyle(e).display !== 'inline' && (e.scrollWidth > e.clientWidth + 1 || !e.matches('.piu-btn') && e.scrollHeight > e.clientHeight + 3)) found.push(`is cut: ${e.scrollWidth} by ${e.scrollHeight} in ${e.clientWidth} by ${e.clientHeight}`);
                    if (e.closest('[data-panel=panel]') && at.right > ends.right) found.push('sticks out');
                    wide.font = getComputedStyle(e).font;
                    if (e.matches('input') && wide.measureText(e.placeholder).width > e.clientWidth) found.push('has no room for its words');
                    return found.map(what => `${e.textContent.trim() || e.placeholder} ${what}`);
                }).concat(document.documentElement.scrollWidth > innerWidth ? ['the page scrolls sideways'] : []);
            }
            """));
    }

    protected static async Task<string[]> BallsAsync(ILocator row, string which = "")
    {
        return await row.Locator($".sh-ball{which} img").EvaluateAllAsync<string[]>("balls => balls.map(ball => ball.alt)");
    }
}
