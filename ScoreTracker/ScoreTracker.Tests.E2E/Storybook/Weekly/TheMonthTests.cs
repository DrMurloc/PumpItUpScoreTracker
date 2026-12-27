using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class TheMonthTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string Week = "/OpenWeek";

    private const string OutsidersOfTheMonth = """
        () => {
            const id = JSON.parse(document.querySelector('.wk-who').dataset.groups)[[...document.querySelectorAll('.wk-who a')].findIndex(chip => chip.ariaCurrent)].id, isIn = row => `${row.dataset.whose ?? id} ${row.dataset.else ?? ''}`.split(' ').includes(id);
            const inside = new Set([...document.querySelectorAll('.wk-month .row')].filter(isIn).map(row => row.querySelector('.piu-player > .name').textContent));
            return [...document.querySelectorAll('[data-pane=month] :is(.row .piu-player > .name, .story b[translate=no], .led > span)')].filter(name => !name.closest('[data-whose][hidden]')).map(name => name.textContent).filter(name => !inside.has(name));
        }
        """;

    private readonly List<string> _broken = [];
    private readonly List<string> _asked = [];
    private IPage _page = null!;

    private ILocator Board => _page.Locator(".wk-month > [data-board]:visible");

    private ILocator Lines => Board.Locator(".piu-board > li:visible");

    private ILocator Rows => Board.Locator(".piu-board > .row:visible");

    private ILocator MonthTab => _page.Locator(".wk-line .piu-tabs > a").Nth(1);

    private ILocator Turn => Board.Locator("[data-rows]:visible");

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _page.CloseAsync();
        Assert.Empty(_broken);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 390)]
    [InlineData(Engine.Chrome, 750)]
    [InlineData(Engine.Safari, 1280)]
    public async Task TheTabAndEachKeyOpenABoardWithoutTheServerTheAddressSaysItAReloadKeepsItAndOneBackLeavesThePage(Engine engine, int width)
    {
        await OpenAsync(engine, width);
        await _page.Context.SetOfflineAsync(true);

        await MonthTab.ClickAsync();

        await ExpectBoardAsync("Combined", "?knows=&chart=s21&tab=month");
        await Expect(_page.Locator(width < 600 ? ".wk-bar .piu-monthdeck" : ".wk-side .piu-monthdeck")).ToBeVisibleAsync();
        await Expect(_page.Locator(".piu-monthdeck:visible, .piu-deck:visible, .wk-boards:visible, .wk-latest:visible")).ToHaveCountAsync(1);
        await Key("Double").ClickAsync();
        await ExpectBoardAsync("Doubles", "?knows=&chart=s21&tab=month&type=Double");
        await Expect(_page.Locator(".wk-side .wk-counts:visible")).ToHaveCountAsync(0);
        await Key("Single").ClickAsync();
        await ExpectBoardAsync("Singles", "?knows=&chart=s21&tab=month&type=Single");
        await Expect(_page.Locator(".wk-side .wk-counts:visible")).ToHaveCountAsync(width < 600 ? 0 : 1);
        Assert.Empty(_asked);

        await _page.Context.SetOfflineAsync(false);
        await _page.ReloadAsync();
        await ExpectBoardAsync("Singles", "?knows=&chart=s21&tab=month&type=Single");
        await _page.Locator(".wk-line .piu-tabs > a").First.ClickAsync();
        await Expect(_page.Locator(".wk-boards .lies[data-pos=now]")).ToHaveAttributeAsync("data-key", "s21");
        await ExpectAddressAsync("?knows=&chart=s21");
        await _page.EvaluateAsync("history.back()");
        await Expect(_page).ToHaveURLAsync(new Regex("/Panel$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowKeysTurnTheBoardsWithTheFocusOnAKeyAndWithoutIt(Engine engine)
    {
        await OpenAsync(engine, 1280, "&tab=month");

        foreach (var (key, opens) in new[] { ("ArrowRight", "Singles"), ("ArrowRight", "Doubles"), ("ArrowRight", "Co-op"), ("ArrowRight", "Co-op"), ("ArrowLeft", "Doubles") })
        {
            await _page.Keyboard.PressAsync(key);
            await Expect(Board.Locator("h2")).ToHaveTextAsync(opens);
        }

        await Key("Double").FocusAsync();
        await _page.Keyboard.PressAsync("ArrowUp");
        await ExpectBoardAsync("Singles", "?knows=&chart=s21&tab=month&type=Single");
        Assert.Equal("Single", await _page.EvaluateAsync<string>("document.activeElement.dataset.key"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    public async Task AFlickTurnsTheBoardsAndAFingerThatScrollsTurnsNothing()
    {
        await OpenAsync(Engine.Chrome, 390, "&tab=month");
        var hand = await _page.Context.NewCDPSessionAsync(_page);

        foreach (var (fromX, toX, fromY, toY, opens) in new[] { (300, 120, 420, 424, "Singles"), (300, 260, 420, 420, "Singles"), (200, 140, 500, 380, "Singles"), (300, 120, 420, 424, "Doubles"), (100, 280, 420, 424, "Singles"), (100, 280, 420, 424, "Combined"), (100, 280, 420, 424, "Combined") })
        {
            await _page.EvaluateAsync("scrollTo(0, 0)");
            await TouchAsync("touchStart", fromX, fromY);
            for (var step = 1; step <= 6; step++) await TouchAsync("touchMove", fromX + (toX - fromX) * step / 6, fromY + (toY - fromY) * step / 6);
            await TouchAsync("touchEnd");
            await Expect(Board.Locator("h2")).ToHaveTextAsync(opens);
        }

        await ExpectAddressAsync("?knows=&chart=s21&tab=month");

        Task TouchAsync(string type, int? x = null, int? y = null) => hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = type, ["touchPoints"] = x == null ? Array.Empty<object>() : new object[] { new { x, y } } });
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome, "#monthly", "Combined", "?chart=s21&tab=month")]
    [InlineData(Engine.Safari, "#monthly", "Combined", "?chart=s21&tab=month")]
    [InlineData(Engine.Chrome, "?knows&chart=s21&type=CoOp&who=rivals#monthly", "Co-op", "?knows=&chart=s21&tab=month&type=CoOp&who=rivals")]
    [InlineData(Engine.Safari, "?knows&chart=s21&type=CoOp&who=rivals#monthly", "Co-op", "?knows=&chart=s21&tab=month&type=CoOp&who=rivals")]
    [InlineData(Engine.Chrome, "?mix=rise&type=Double#monthly", "H. Doubles", "?mix=rise&chart=s21&tab=month&type=Double")]
    [InlineData(Engine.Safari, "?week=x#monthly", "Combined", "?week=x&chart=s21&tab=month")]
    public async Task TheOldAddressOfTheMonthOpensItAndTheAddressSaysSo(Engine engine, string address, string opens, string says)
    {
        await OpenPageAsync(engine, 390, address);

        await ExpectBoardAsync(opens, says);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AllRowsComeAtOnceWithoutTheServerInTheirOrderWithTheFocusOnTheFirstOfThemAndGoAgain(Engine engine)
    {
        await OpenAsync(engine, 390, "&tab=month");
        await _page.Context.SetOfflineAsync(true);
        await ExpectTheFirstTwentyAsync();

        await Turn.ClickAsync();

        await Expect(Rows).ToHaveCountAsync(OpenWeekPage.PlayersOfTheMonth);
        await Expect(Lines).ToHaveCountAsync(OpenWeekPage.PlayersOfTheMonth);
        Assert.Equal(Enumerable.Range(1, OpenWeekPage.PlayersOfTheMonth).Select(place => $"{place}"), await Rows.Locator(".place:visible").AllTextContentsAsync());
        Assert.Equal("21", await _page.EvaluateAsync<string>("document.activeElement.closest('.row').querySelector('.place:not([hidden])').textContent"));
        await Expect(Turn).ToHaveTextAsync("Show the first 20");
        await Turn.ClickAsync();
        await ExpectTheFirstTwentyAsync();
        Assert.True(await Turn.EvaluateAsync<bool>("button => button === document.activeElement"));
        await Turn.ClickAsync();
        await Expect(Lines).ToHaveCountAsync(OpenWeekPage.PlayersOfTheMonth);

        async Task ExpectTheFirstTwentyAsync()
        {
            await Expect(Lines).ToHaveCountAsync(20 + 2);
            await Expect(Lines.Nth(20)).ToContainTextAsync("13 more");
            await Expect(Rows.Last).ToHaveAttributeAsync("data-mark", "you");
            await Expect(Turn).ToContainTextAsync($"Show all {OpenWeekPage.PlayersOfTheMonth}");
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, false)]
    public async Task WhileAGroupIsPickedNobodyFromOutsideItIsNamedWhetherAllRowsCameBeforeThePickOrAfterIt(Engine engine, bool isOpenedFirst)
    {
        await OpenAsync(engine, 390, "&tab=month");
        if (isOpenedFirst) await Turn.ClickAsync();

        foreach (var at in new[] { 1, 2, 5, 8, 9, 0 })
        {
            await _page.Locator(".wk-who a").Nth(at).ClickAsync();
            if (!isOpenedFirst && await Turn.CountAsync() > 0 && (await Turn.TextContentAsync())!.Contains("Show all", StringComparison.Ordinal)) await Turn.ClickAsync();

            Assert.Equal((at, ""), (at, string.Join(", ", await _page.EvaluateAsync<string[]>(OutsidersOfTheMonth))));
            var places = await Rows.Locator(".place:visible").AllTextContentsAsync();
            Assert.Equal(Enumerable.Range(1, places.Count).Select(place => $"{place}"), places);
            await Expect(Board.Locator(".lead > small:visible")).ToHaveTextAsync($"of {places.Count}");
        }

        await Expect(Rows).ToHaveCountAsync(OpenWeekPage.PlayersOfTheMonth);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneAPickThatOpensAChartFarFromTheOneThatWasOpenStaysOnTheMonthAndTheWeekHasItThen(Engine engine)
    {
        const string chart = "d27", group = "Third Crew";
        var reelsKey = ".wk-bar .piu-deck .key[aria-selected=true]";
        await OpenAsync(engine, 390, $"&chart={chart}");
        await Expect(_page.Locator(reelsKey)).ToHaveAttributeAsync("data-key", chart);
        var opens = await _page.EvaluateAsync<string>("group => JSON.parse(document.querySelector('.wk-who').dataset.groups)[[...document.querySelectorAll('.wk-who a')].findIndex(chip => chip.textContent.trim() === group)].opens", group);
        Assert.NotEqual(chart, opens);
        await MonthTab.ClickAsync();

        await _page.Locator(".wk-who").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = group, Exact = true }).ClickAsync();
        await TheReelRestsAsync();

        await Expect(Board.Locator("h2")).ToHaveTextAsync("Combined");
        Assert.Equal($"month {opens}", await _page.EvaluateAsync<string>("(at => `${at.get('tab')} ${at.get('chart')}`)(new URLSearchParams(location.search))"));
        await _page.Locator(".wk-line .piu-tabs > a").First.ClickAsync();
        await TheReelRestsAsync();
        await Expect(_page.Locator(reelsKey)).ToHaveAttributeAsync("data-key", opens);
        await Expect(_page.Locator(".wk-boards .lies[data-pos=now]")).ToHaveAttributeAsync("data-key", opens);
        await Expect(_page.Locator(reelsKey)).ToBeInViewportAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AGroupPickedBeforeTheMonthIsOpenedIsPickedInItToo(Engine engine)
    {
        await OpenAsync(engine, 1280, "&tab=month&who=rivals");
        var drawn = await SeenAsync();
        await OpenAsync(engine, 1280);

        await _page.Locator(".wk-who a").Nth(1).ClickAsync();
        await MonthTab.ClickAsync();
        Assert.Equal(drawn, await SeenAsync());
        await _page.Locator(".wk-who a").Nth(0).ClickAsync();
        await _page.Locator(".wk-who a").Nth(1).ClickAsync();
        Assert.Equal(drawn, await SeenAsync());

        async Task<string> SeenAsync() => string.Join('\n', await _page.Locator("[data-pane=month]:visible").EvaluateAllAsync<string[]>("panes => panes.map(pane => pane.innerText.replace(/\\s+/g, ' '))"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-021")]
    [InlineData(Engine.Chrome, 750)]
    [InlineData(Engine.Safari, 1280)]
    public async Task APressOnWhatCountsOpensItsBoardAndOneFromAnotherWeekLeadsToTheChart(Engine engine, int width)
    {
        await OpenAsync(engine, width, "&tab=month");
        var counted = _page.Locator(".wk-counts:visible a");
        await Expect(counted).ToHaveCountAsync(6);
        Assert.DoesNotContain("WeeklyCharts", await counted.Last.GetAttributeAsync("href"));

        await counted.First.ClickAsync();

        await Expect(_page.Locator(".wk-boards .lies[data-pos=now]")).ToHaveAttributeAsync("data-key", "d27");
        await Expect(_page.Locator(".wk-month")).ToBeHiddenAsync();
        await ExpectAddressAsync("?knows=&chart=d27");
        Assert.Empty(_asked);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(Engine.Chrome, "knows")]
    [InlineData(Engine.Safari, "knows")]
    [InlineData(Engine.Chrome, "visitor")]
    [InlineData(Engine.Chrome, "mix=rise")]
    [InlineData(Engine.Chrome, "mix=phoenix")]
    public async Task AtEveryWidthNothingIsCoveredOrCutAndThePageIsNoWiderThanTheScreen(Engine engine, string reader)
    {
        await OpenPageAsync(engine, 390, $"?{reader}&tab=month");
        foreach (var width in new[] { 360, 390, 599, 600, 750, 959, 960, 1280 })
        {
            await _page.SetViewportSizeAsync(width, 844);
            Assert.Equal((width, ""), (width, await _page.EvaluateAsync<string>("""
                () => {
                    const seen = [...document.querySelectorAll('[data-pane=month]')].filter(pane => pane.checkVisibility()), at = part => part.getBoundingClientRect(), decks = seen.flatMap(pane => [...pane.querySelectorAll('.piu-monthdeck')]).filter(deck => deck.checkVisibility()), board = at([...document.querySelectorAll('.wk-month .piu-openboard')].find(each => each.checkVisibility()));
                    const cut = seen.flatMap(pane => [...pane.querySelectorAll('.piu-monthdeck b, .piu-monthdeck .mine, .lead, .titles > .piu-eyebrow, .story, .cell, .piu-panel h2, .piu-panel .note')]).filter(part => part.checkVisibility() && part.scrollWidth > part.clientWidth + 1 && getComputedStyle(part).display !== 'inline').map(part => part.textContent.trim());
                    return [decks.length === 1 ? '' : `${decks.length} rows of keys`, ...cut.map(words => `cut: ${words}`), innerWidth >= 600 && decks.length === 1 && at(decks[0]).right >= board.left ? 'the keys are not left of the board' : '', document.documentElement.scrollWidth > innerWidth ? 'the page is wider' : ''].filter(Boolean).join(', ');
                }
                """)));
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutScriptsTheAddressStillOpensTheMonth(Engine engine)
    {
        await OpenPageAsync(engine, 1280, "?knows&tab=month&type=Single", runsScripts: false);

        await Expect(Board.Locator("h2")).ToHaveTextAsync("Singles");
        await Expect(_page.Locator(":is(.wk-boards, .wk-latest):visible")).ToHaveCountAsync(0);
        await Expect(Rows.First.Locator(".place:visible")).ToHaveTextAsync("1");
        await Expect(_page.Locator(".wk-counts:visible a")).ToHaveCountAsync(6);
    }

    private Task OpenAsync(Engine engine, int width, string query = "") => OpenPageAsync(engine, width, $"?knows{query}");

    private async Task OpenPageAsync(Engine engine, int width, string address, bool runsScripts = true)
    {
        if (_page != null) await _page.CloseAsync();
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = width < 960 ? 844 : 800 }, HasTouch = width < 960, JavaScriptEnabled = runsScripts }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.GotoAsync("/Panel");
        await _page.GotoAsync(Week + address);
        _asked.Clear();
        _page.Request += (_, request) =>
        {
            if (request.Url.StartsWith("http://127.0.0.1", StringComparison.Ordinal) && !request.Url.Contains("/_blazor", StringComparison.Ordinal) && !request.Url.Contains("/fonts/", StringComparison.Ordinal)) _asked.Add(request.Url);
        };
    }

    private Task TheReelRestsAsync() => _page.WaitForFunctionAsync("() => { const at = document.querySelector('.wk-bar .rail').scrollLeft; if (at !== window.stoodAt) Object.assign(window, { stoodAt: at, since: performance.now() }); return performance.now() - since > 700; }");

    private ILocator Key(string board) => _page.Locator($".piu-monthdeck:visible [data-key={board}]");

    private async Task ExpectBoardAsync(string name, string address)
    {
        await Expect(Board.Locator("h2")).ToHaveTextAsync(name);
        await ExpectAddressAsync(address);
    }

    private Task ExpectAddressAsync(string query) => _page.WaitForFunctionAsync("query => { const [now, should] = [location.search, query].map(each => new URLSearchParams(each)); now.sort(); should.sort(); return `${now}` === `${should}` && location.hash === ''; }", query);
}
