using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class RecordTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string SaysWhatIsLit = """
        window.lit = []; new MutationObserver(seen => { for (const { target } of seen) if (target.dataset.lit !== undefined) lit.push(target); }).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-lit'] });
        """;

    private readonly List<string> _broken = [];
    private IPage _page = null!;

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    private ILocator Form => _page.Locator("#wk-record:modal");

    private ILocator Said => _page.Locator(".piu-toast");

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _page.CloseAsync();
        Assert.Empty(_broken);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData(Engine.Chrome, 390, "d18", "Everyone", 5)]
    [InlineData(Engine.Safari, 390, "d18", "Everyone", 5)]
    [InlineData(Engine.Chrome, 1280, "s21", "Rivals", 2)]
    [InlineData(Engine.Safari, 1280, "s21", "Rivals", 2)]
    [InlineData(Engine.Chrome, 750, "daily", "Everyone", 2)]
    [InlineData(Engine.Safari, 750, "daily", "Everyone", 2)]
    public async Task ARecordedScoreIsOnTheSameBoardWithYourRowLitInItsPlaceSaidOnceAndOneBackLeavesThePage(Engine engine, int width, string chart, string group, int place)
    {
        await OpenAsync(engine, width, chart);
        await Expect(Now).ToHaveAttributeAsync("data-key", chart);
        await _page.Locator(".wk-who").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = group, Exact = true }).ClickAsync();
        var score = SampleWeek.BoardOf(SampleWeek.Keys.Single(key => key.Id == chart)).Single(entry => entry.Mark == PlayerMark.You).Score;
        await OpenTheFormAsync();
        await Expect(Form.Locator("h2")).ToHaveTextAsync(SampleWeek.Keys.Single(key => key.Id == chart).Chart.Song.Name);
        await Expect(Form.Locator(".piu-tail")).ToHaveTextAsync($"Your score {score:N0}");
        var pictures = new TaskCompletionSource();
        await _page.RouteAsync("**/*.png", async route =>
        {
            await pictures.Task;
            await route.AbortAsync();
        });

        await _page.Keyboard.TypeAsync($"{(int)score}");
        await _page.Keyboard.PressAsync("Enter");

        await _page.WaitForFunctionAsync("() => window.wasThere === undefined && window.lit?.length > 0");
        Assert.Equal($"{place} in its place", await WhereItIsAsync());
        await Expect(Said).ToHaveTextAsync($"{score:N0} is on the board, #{place}");
        pictures.SetResult();
        await _page.WaitForLoadStateAsync(LoadState.Load);
        await _page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        Assert.Equal($"{place} in its place", await WhereItIsAsync());
        Assert.Equal("one, round all it says", await RingAsync());
        await Expect(Now).ToHaveAttributeAsync("data-key", chart);
        await Expect(_page).ToHaveURLAsync(new Regex($"\\?knows=&connects=&chart={chart}{(group == "Everyone" ? "" : "&who=rivals")}$", RegexOptions.None, TimeSpan.FromSeconds(1)));

        await _page.ReloadAsync();
        await OpenTheFormAsync();
        await Expect(Said).ToHaveCountAsync(0);
        Assert.Equal(0, await _page.EvaluateAsync<int>("lit.length"));
        await _page.Keyboard.PressAsync("Escape");
        await Expect(Form).ToHaveCountAsync(0);
        await _page.EvaluateAsync("history.back()");
        await Expect(_page).ToHaveURLAsync(new Regex("/Panel$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhereYouAreNotOnTheBoardAfterwardsNothingIsSaidAndNothingIsLit(Engine engine)
    {
        await OpenAsync(engine, 390, "s22");
        await Expect(Now).ToHaveAttributeAsync("data-key", "s22");
        await OpenTheFormAsync();
        await Expect(Form.Locator(".piu-tail")).ToHaveCountAsync(0);

        await _page.Keyboard.TypeAsync("912345");
        await _page.Keyboard.PressAsync("Enter");

        await _page.WaitForFunctionAsync("() => window.wasThere === undefined && document.documentElement.hasAttribute('data-record-ready')");
        await Expect(Now).ToHaveAttributeAsync("data-key", "s22");
        await OpenTheFormAsync();
        await Expect(Said).ToHaveCountAsync(0);
        Assert.Equal(0, await _page.EvaluateAsync<int>("lit.length"));
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task NothingIsCutInTheFormOnANarrowPhone(string language, Engine engine)
    {
        await OpenAsync(engine, 360, $"s21&language={language}");
        await OpenTheFormAsync();
        var result = Form.Locator("select");

        foreach (var (typed, picked) in new[] { ("", 0), ("986", 0), ("98612", 0), ("986540", 1), ("900000", 1), ("1000001", 0) })
        {
            await Form.Locator(".digits > input").FillAsync(typed);
            await result.SelectOptionAsync(new SelectOptionValue { Index = picked });
            await Form.Locator("[type=submit]").FocusAsync();
            await Expect(Form.Locator("select [data-on]")).ToHaveJSPropertyAsync("index", picked);
            Assert.Equal((typed, ""), (typed, string.Join(", ", await _page.EvaluateAsync<string[]>("""
                () => [...document.querySelectorAll('#wk-record :is(.piu-eyebrow, .piu-h2, label, .words, .line, .line *, .piu-tail, .piu-btn, .piu-btn > .label)')]
                    .filter(part => part.checkVisibility() && getComputedStyle(part).display !== 'inline' && (part.scrollWidth > part.clientWidth + 1 || part.matches('.words') && part.closest('select').offsetHeight > 65)).map(part => `${part.className} ${part.textContent.trim()}: ${part.scrollWidth} in ${part.clientWidth}`)
                    .concat(document.querySelector('#wk-record').scrollWidth > innerWidth ? ['the form is wider'] : [])
                """))));
        }
    }

    public static TheoryData<string, Engine> Languages() => OpenWeekTests.Languages();

    private async Task OpenAsync(Engine engine, int width, string chart)
    {
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = 740 }, HasTouch = width < 960 }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.GotoAsync("/Panel");
        await _page.AddInitScriptAsync(SaysWhatIsLit);
        await _page.GotoAsync($"/OpenWeek?knows&connects&chart={chart}");
    }

    private async Task OpenTheFormAsync()
    {
        await _page.WaitForFunctionAsync("() => document.documentElement.hasAttribute('data-record-ready')");
        await Now.Locator("[data-record]").ClickAsync();
        await Expect(Form.Locator(".digits > input")).ToBeFocusedAsync();
        await _page.EvaluateAsync("window.wasThere = true");
    }

    private Task<string> RingAsync() => _page.EvaluateAsync<string>("""
        () => {
            const row = lit.at(-1), under = [...row.querySelectorAll('.under')].find(each => each.checkVisibility()).getBoundingClientRect(), rings = [row, ...row.querySelectorAll('*')].filter(part => getComputedStyle(part).outlineStyle !== 'none' && part.checkVisibility());
            if (rings.length !== 1 || !row.contains(document.activeElement)) return `${rings.length}, and the focus is on ${document.activeElement.outerHTML.slice(0, 80)}`;
            const { outlineOffset } = getComputedStyle(rings[0]), by = Number.parseFloat(outlineOffset), { left, top, right, bottom } = rings[0].getBoundingClientRect();
            return left - by <= under.left && right + by >= under.right && top - by <= under.top && bottom + by >= under.bottom ? 'one, round all it says' : `it ends at ${bottom + by}, and the second line goes from ${under.top} to ${under.bottom}`;
        }
        """);

    private Task<string> WhereItIsAsync() => _page.EvaluateAsync<string>("""
        () => {
            const row = lit.at(-1), at = part => part.getBoundingClientRect(), before = [...row.parentElement.children].filter(each => each.checkVisibility()).findLast(each => each !== row && each.compareDocumentPosition(row) & Node.DOCUMENT_POSITION_FOLLOWING);
            const { top, bottom } = at(row), isInSight = top >= at(document.querySelector('[data-panel=bar]')).bottom && bottom <= innerHeight && row.contains(document.elementFromPoint(innerWidth - 100, (top + bottom) / 2) ?? document.body);
            return `${[...row.querySelectorAll('.place')].find(each => each.checkVisibility()).innerText.trim()} ${!isInSight ? `from ${top} to ${bottom}` : before && Math.abs(at(before).bottom - top) > 1.5 ? 'held at the edge' : 'in its place'}`;
        }
        """);
}
