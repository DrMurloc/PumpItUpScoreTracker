using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class LatestTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string Week = "/OpenWeek";

    private const string SaysTheTabsIn = """
        window.sayTabsIn = ([week, month, latest]) => {
            const [first, middle, last] = document.querySelector('.wk-line .piu-tabs').children;
            for (const [tab, words] of [[first, week], [middle, month], [last, latest]]) tab.firstChild.data = words;
            for (const count of last.querySelectorAll('.piu-count')) count.textContent = '88';
        };
        """;

    private readonly List<string> _broken = [];
    private readonly List<string> _asked = [];
    private IPage _page = null!;

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    private ILocator Latest => _page.Locator(".wk-latest");

    private ILocator News => Latest.Locator(".piu-news:visible");

    private ILocator WholeWeek => Latest.GetByText("Show the whole week");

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
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 390)]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Safari, 1280)]
    public async Task TheTabOpensWithoutTheServerTheAddressSaysSoAReloadKeepsItAndOneBackLeavesThePage(Engine engine, int width)
    {
        await OpenAsync(engine, width);
        await Expect(Now).ToBeVisibleAsync();
        await Expect(Latest).ToBeHiddenAsync();

        await LatestTab.ClickAsync();

        await Expect(Latest).ToBeVisibleAsync();
        await Expect(Now).ToBeHiddenAsync();
        await Expect(_page.Locator(".wk-line [aria-current]")).ToContainTextAsync("Latest");
        await ExpectAddressAsync("?knows=&chart=s21&tab=latest");
        await Chip("Rivals").ClickAsync();
        await ExpectAddressAsync("?knows=&chart=s21&tab=latest&who=rivals");
        Assert.Empty(_asked);

        await _page.ReloadAsync();
        await Expect(Latest).ToBeVisibleAsync();
        await WeekTab.ClickAsync();
        await Expect(Now).ToBeVisibleAsync();
        await ExpectAddressAsync("?knows=&chart=s21&who=rivals");
        await _page.EvaluateAsync("history.back()");
        await Expect(_page).ToHaveURLAsync(new Regex("/Panel$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome, 390, "")]
    [InlineData(Engine.Safari, 390, "")]
    [InlineData(Engine.Chrome, 1280, "&who=known")]
    [InlineData(Engine.Safari, 1280, "&who=known")]
    public async Task APressOnAnEntryAndOnAKeyOpensItsBoardWithThatPlayersRowLitAndInSight(Engine engine, int width, string who)
    {
        await OpenAsync(engine, width, $"&tab=latest{who}");
        await WholeWeek.ClickAsync();
        await _page.EvaluateAsync("() => { window.lit = []; new MutationObserver(seen => { for (const { target } of seen) if (target.dataset.lit !== undefined) lit.push(target); }).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-lit'] }); }");

        foreach (var way in new[] { ".piu-news:not([data-run]):not([hidden]) .on >> nth=-1", ".piu-news:not([data-run]):not([hidden]) .on >> nth=0", ".piu-news[data-run] .one >> nth=-1" })
        {
            var link = Latest.Locator(way);
            var (chart, player) = (await link.EvaluateAsync<string>("link => new URL(link.href).searchParams.get('chart')"), await link.EvaluateAsync<string>("link => link.closest('.piu-news').querySelector('.piu-player > .name').textContent"));

            await link.ClickAsync();

            await Expect(Latest).ToBeHiddenAsync();
            await Expect(Now).ToHaveAttributeAsync("data-key", chart);
            await _page.WaitForFunctionAsync("() => lit.length > 0");
            var row = await _page.EvaluateAsync<string>("""
                () => {
                    const row = lit.splice(0).at(-1), { top, bottom } = row.getBoundingClientRect(), under = document.elementFromPoint(innerWidth / 2, (top + bottom) / 2);
                    return [row.querySelector('.piu-player > .name').textContent, row.closest('.lies').dataset.key, top >= 0 && bottom <= innerHeight && row.contains(under) ? 'in sight' : `${top} to ${bottom}`, row.contains(document.activeElement) || document.activeElement.matches('h2 a') ? '' : 'no focus'].join(' ').trim();
                }
                """);
            Assert.Equal($"{player} {chart} in sight", row);
            await ExpectAddressAsync($"?knows=&chart={chart}{who}");
            await LatestTab.ClickAsync();
            await Expect(Latest).ToBeVisibleAsync();
        }

        Assert.Empty(_asked);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome, "knows")]
    [InlineData(Engine.Safari, "knows")]
    [InlineData(Engine.Chrome, "visitor")]
    [InlineData(Engine.Safari, "visitor")]
    public async Task TheWholeWeekComesWithoutTheServerWithTheFocusOnItsFirstEntryAndEachDayOnce(Engine engine, string reader)
    {
        await OpenAsync(engine, 390, "&tab=latest", reader: reader);
        if (reader == "visitor") Assert.InRange(await Latest.Locator(".piu-news:visible a[data-chart]").CountAsync(), 10, 20);
        var (first, days) = (await News.CountAsync(), await Latest.Locator("h2:visible").AllTextContentsAsync());
        Assert.Contains(days[0], (string[])["Today", "Yesterday"]);
        await _page.Context.SetOfflineAsync(true);

        await WholeWeek.ClickAsync();

        await Expect(WholeWeek).ToBeHiddenAsync();
        Assert.InRange(await News.CountAsync(), first + 1, 500);
        Assert.Equal(first, await _page.EvaluateAsync<int>("[...document.querySelectorAll('.wk-latest .piu-news')].filter(row => row.checkVisibility()).indexOf(document.activeElement.closest('.piu-news'))"));
        var moments = await Latest.Locator("time").EvaluateAllAsync<string[]>("times => times.filter(time => time.checkVisibility()).map(time => time.dateTime)");
        Assert.Equal(moments.OrderDescending(), moments);
        Assert.DoesNotContain("UTC", await Latest.InnerTextAsync());
        var names = await Latest.Locator("h2:visible").AllTextContentsAsync();
        Assert.Equal(names.Distinct(), names);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-017")]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, false)]
    public async Task WhileAGroupIsPickedNobodyFromOutsideItIsNamedAndTheTabCountsWhatItHas(Engine engine, bool isWholeWeekOpenedFirst)
    {
        await OpenAsync(engine, 390, "&tab=latest");
        if (isWholeWeekOpenedFirst) await WholeWeek.ClickAsync();

        foreach (var at in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0 })
        {
            await _page.Locator(".wk-who a").Nth(at).ClickAsync();
            if (!isWholeWeekOpenedFirst && await WholeWeek.IsVisibleAsync()) await WholeWeek.ClickAsync();

            Assert.Empty(await _page.EvaluateAsync<string[]>("""
                () => {
                    const chips = [...document.querySelectorAll('.wk-who a')], id = JSON.parse(document.querySelector('.wk-who').dataset.groups)[chips.findIndex(chip => chip.ariaCurrent)].id, isDrawn = part => part.closest('[hidden]:not(.wk-boards)') === null;
                    const isIn = part => (part.closest('[data-whose]')?.dataset.whose ?? id).split(' ').includes(id), nameOf = row => row.querySelector('.piu-player > .name').textContent, wrong = [];
                    for (const board of document.querySelectorAll('.wk-boards .lies')) {
                        const rows = [...board.querySelectorAll('.row:not(.pinned)')], own = rows.filter(isIn).map(nameOf), all = rows.map(nameOf), story = [...board.querySelectorAll('.wk-told')].filter(isDrawn);
                        if (story.length !== (own.length > 0 ? 1 : 0)) wrong.push(`${board.dataset.key} has ${story.length} lines`);
                        for (const name of story.flatMap(line => [...line.querySelectorAll('b[translate=no]')]).map(name => name.textContent)) if (!own.includes(name)) wrong.push(`${board.dataset.key} names ${name}`);
                    }
                    const news = [...document.querySelectorAll('.wk-latest .piu-news')].filter(isDrawn), known = new Set([...document.querySelectorAll('.wk-boards .row')].filter(isIn).filter(row => id !== 'everyone' || row.matches('[data-mark], [data-land]')).map(nameOf));
                    for (const row of news) if (!isIn(row) || !known.has(nameOf(row))) wrong.push(`the Latest names ${nameOf(row)}`);
                    if ([...document.querySelectorAll('.wk-others')].some(isDrawn) !== (id === 'everyone')) wrong.push('others counted');
                    const count = [...document.querySelectorAll('.wk-line .piu-count')].filter(isDrawn).map(each => Number(each.textContent))[0] ?? 0;
                    const fresh = news.filter(row => row.dataset.mark !== 'you' && ['Today', 'Yesterday'].includes(row.closest('section').querySelector('h2').textContent)).reduce((sum, row) => sum + row.querySelectorAll('a[data-chart]').length, 0);
                    return count === fresh ? wrong : [...wrong, `the tab says ${count} and it has ${fresh}`];
                }
                """));
            if (!isWholeWeekOpenedFirst) await _page.ReloadAsync();
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneAPickThatOpensAnotherChartLeavesTheLatestOpenOnceTheReelHasComeToRest(Engine engine)
    {
        const string chart = "d27", group = "Third Crew";
        await OpenAsync(engine, 390, $"&tab=latest&chart={chart}");
        await Expect(_page.Locator(".wk-bar .piu-deck .key[aria-selected=true]")).ToHaveAttributeAsync("data-key", chart);
        var opens = await _page.EvaluateAsync<string>("group => JSON.parse(document.querySelector('.wk-who').dataset.groups)[[...document.querySelectorAll('.wk-who a')].findIndex(chip => chip.textContent.trim() === group)].opens", group);
        Assert.NotEqual(chart, opens);

        await Chip(group).ClickAsync();
        await TheReelRestsAsync();

        await Expect(Latest).ToBeVisibleAsync();
        await Expect(_page.Locator(".wk-bar .piu-deck .key[aria-selected=true]")).ToHaveAttributeAsync("data-key", opens);
        Assert.Equal($"latest {opens}", await _page.EvaluateAsync<string>("(at => `${at.get('tab')} ${at.get('chart')}`)(new URLSearchParams(location.search))"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OlderDaysOfAGroupWithNothingNewShowAtOnceAndFoldAgainForEveryone(Engine engine)
    {
        await OpenAsync(engine, 390, "&tab=latest&idle");
        var before = await News.CountAsync();
        await Expect(WholeWeek).ToBeVisibleAsync();

        await Chip("Fourth Crew").ClickAsync();
        await Expect(WholeWeek).ToBeHiddenAsync();
        Assert.InRange(await News.CountAsync(), 1, 500);
        Assert.DoesNotContain("Yesterday", await Latest.Locator("h2:visible").AllTextContentsAsync());
        await Chip("Everyone").ClickAsync();

        await Expect(WholeWeek).ToBeVisibleAsync();
        await Expect(News).ToHaveCountAsync(before);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AHandOnTheLadderTheReelOrTheBarsLeadsBackToTheBoardsAlsoToTheOneThatWasOpen(Engine engine)
    {
        await OpenAsync(engine, 1280, "&tab=latest");
        await BackToTheBoardAsync(".wk-side .piu-deck .key[aria-selected=true]", "s21");
        await BackToTheBoardAsync(".wk-side [data-key=d20]", "d20");
        await LatestTab.ClickAsync();
        await _page.EvaluateAsync("document.activeElement.blur()");
        await _page.Keyboard.PressAsync("ArrowRight");
        await ExpectBoardAsync("s19");

        await _page.SetViewportSizeAsync(390, 844);
        await BackToTheBoardAsync(".wk-bar .piu-deck .key[aria-selected=true]", "s19");
        await BackToTheBoardAsync(".wk-bar .key[data-key=d19]", "d19");
        await LatestTab.ClickAsync();
        var bar = (await _page.Locator(".piu-activity > [data-key=s15]").BoundingBoxAsync())!;
        await _page.Mouse.ClickAsync(bar.X + bar.Width / 2, bar.Y + bar.Height / 2);
        await ExpectBoardAsync("s15");
        await LatestTab.ClickAsync();
        await _page.Locator(".wk-pull").ClickAsync();
        await _page.Locator("#wk-all:modal .key[aria-selected=true]").ClickAsync();
        await ExpectBoardAsync("s15");

        var reel = (await _page.Locator(".wk-bar .rail").BoundingBoxAsync())!;
        var (x, y) = (reel.X + reel.Width / 2, reel.Y + reel.Height / 2);
        await LatestTab.ClickAsync();
        await Chip("Rivals").ClickAsync();
        await TheReelRestsAsync();
        await Expect(Latest).ToBeVisibleAsync();
        await _page.Mouse.MoveAsync(x, y);
        await _page.Mouse.WheelAsync(600, 0);
        await Expect(Latest).ToBeHiddenAsync();
        await Chip("Everyone").ClickAsync();
        await LatestTab.ClickAsync();
        await TheReelRestsAsync();
        await _page.Mouse.MoveAsync(x, y);
        await _page.Mouse.DownAsync();
        await _page.Mouse.MoveAsync(x + 150, y, new MouseMoveOptions { Steps = 12 });
        await _page.Mouse.UpAsync();
        await Expect(Latest).ToBeHiddenAsync();

        async Task BackToTheBoardAsync(string press, string chart)
        {
            if (await Latest.IsHiddenAsync()) await LatestTab.ClickAsync();
            await _page.Locator(press).ClickAsync();
            await ExpectBoardAsync(chart);
        }

        async Task ExpectBoardAsync(string chart)
        {
            await Expect(Now).ToHaveAttributeAsync("data-key", chart);
            await Expect(Now).ToBeVisibleAsync();
            await Expect(Latest).ToBeHiddenAsync();
            await ExpectAddressAsync($"?knows=&chart={chart}");
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [MemberData(nameof(InNineLanguages))]
    public async Task ThreeTabsAndTheListOfWeeksShareOneLineAndNothingOfThemIsCut(string language, string[] tabs, string weekOf, Engine engine)
    {
        await OpenAsync(engine, 360, "&tab=latest");
        await _page.EvaluateAsync($"() => {{ {SaysTheTabsIn} }}");
        await _page.EvaluateAsync("async ([language, weekOf, ...tabs]) => { document.documentElement.lang = language; sayTabsIn(tabs); document.querySelector('.wk-weeks .label').textContent = weekOf; await document.fonts.ready; }", (string[])[language, weekOf, .. tabs]);

        foreach (var width in new[] { 360, 375, 390, 412, 599, 600, 640, 700, 750, 820, 959, 960, 1024, 1280 })
        {
            await _page.SetViewportSizeAsync(width, 844);
            Assert.Equal((width, ""), (width, await _page.EvaluateAsync<string>("""
                async () => {
                    const look = () => {
                        const row = document.querySelector('.wk-line .piu-tabs'), at = part => part.getBoundingClientRect(), [tabs, picker, left, name] = [row, ...['.wk-weeks', '.wk-name > p', '.wk-name > h1'].map(what => document.querySelector(what))].map(at), last = at(row.lastElementChild);
                        const fades = ['--fade-l', '--fade-r'].map(side => Number.parseFloat(getComputedStyle(row).getPropertyValue(side)) || 0), isOver = (one, other) => one.left < other.right - .5 && other.left < one.right - .5 && one.top < other.bottom - .5 && other.top < one.bottom - .5;
                        return [row.scrollWidth > row.clientWidth ? `the tabs need ${row.scrollWidth} and have ${row.clientWidth}` : '', Math.abs(at(row.firstElementChild).top - last.top) > .5 || Math.abs((last.top + last.bottom) - (picker.top + picker.bottom)) / 2 > 6 ? 'not one line' : '',
                            isOver(last, picker) ? 'the last tab is under the list' : '', isOver(left, last) || isOver(left, picker) || isOver(left, name) ? 'the time left covers something' : '', fades.some(fade => fade > 0) ? `faded by ${fades}` : '',
                            document.documentElement.scrollWidth > innerWidth ? 'the page is wider' : ''].filter(Boolean).join(', ');
                    };
                    for (const until = performance.now() + 30_000; look() !== '' && performance.now() < until;) await new Promise(done => setTimeout(done, 50));
                    return look();
                }
                """)));
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithTheLastTabOpenFromTheStartTheFirstIsNotLeftFadedOnceTheFontIsThere(Engine engine)
    {
        var font = new TaskCompletionSource();
        await OpenAsync(engine, 390, "&tab=latest", async page =>
        {
            await page.RouteAsync("**/fonts/**", async route =>
            {
                await font.Task;
                await route.ContinueAsync();
            });
            await page.AddInitScriptAsync(SaysTheTabsIn + """
                new MutationObserver((_, own) => {
                    if (!document.querySelector('.wk-line .piu-tabs + *')) return; own.disconnect();
                    document.head.insertAdjacentHTML('beforeend', `<style>:root { --font-display: 'Barlow Condensed', Verdana, 'DejaVu Sans' !important }</style>`); sayTabsIn(['Settimana', 'Mese', 'Novità']);
                }).observe(document, { subtree: true, childList: true });
                """);
        });
        const string row = "document.querySelector('.wk-line .piu-tabs')";
        await _page.WaitForFunctionAsync($"() => {row}.scrollLeft > 0 && {row}.scrollWidth > {row}.clientWidth");

        font.SetResult();

        await _page.WaitForFunctionAsync($"() => {row}.scrollWidth <= {row}.clientWidth");
        await _page.WaitForFunctionAsync($"() => ['--fade-l', '--fade-r'].every(side => !(Number.parseFloat(getComputedStyle({row}).getPropertyValue(side)) > 0))");
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task HowLastWeekEndedStandsOverTheBoardAtEveryWidthAndLeadsThereWithTheGroupThatIsPicked(Engine engine)
    {
        await OpenAsync(engine, 390, "&monday");
        var line = _page.Locator(".wk-last");
        await Expect(line).ToContainTextAsync("#2 of 7");

        foreach (var (width, height) in new[] { (360, 740), (390, 844), (600, 740), (750, 740), (750, 600), (959, 740), (960, 740), (1280, 800) })
        {
            await _page.SetViewportSizeAsync(width, height);
            Assert.Equal((width, height, ""), (width, height, await _page.EvaluateAsync<string>("""
                () => {
                    const [chips, last, board, side] = ['.wk-who .piu-chips', '.wk-last', '.wk-boards [data-pos=now] .piu-openboard', '.wk-side'].map(what => document.querySelector(what).getBoundingClientRect()), lefts = document.querySelector('.wk-side').checkVisibility() && side.right < last.left;
                    return [chips.bottom - last.top > 8 ? 'the chips cover it' : '', last.bottom > board.top ? 'it covers the board' : '', board.top - last.bottom > 16 ? 'far from the board' : '', Math.abs(last.left - (innerWidth < 960 ? board.left : side.left)) > 1 ? `it begins at ${last.left}` : '',
                        innerWidth >= 600 && innerWidth < 960 && !lefts ? 'the ladder is under it' : '', document.documentElement.scrollWidth > innerWidth ? 'the page is wider' : ''].filter(Boolean).join(', ');
                }
                """)));
        }

        await Chip("Rivals").ClickAsync();
        await line.ClickAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?week=2026-12-14&who=rivals$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    public static TheoryData<string, string[], string, Engine> InNineLanguages()
    {
        var rows = new TheoryData<string, string[], string, Engine>();
        foreach (var (language, tabs, weekOf) in new (string, string[], string)[]
                 {
                     ("en-US", ["Week", "Month", "Latest"], "Week of"), ("es-ES", ["Semana", "Mes", "Lo último"], "Semana del"), ("es-MX", ["Semana", "Mes", "Lo último"], "Semana del"), ("fr-FR", ["Semaine", "Mois", "Activité"], "Semaine du"),
                     ("it-IT", ["Settimana", "Mese", "Novità"], "Settimana del"), ("ja-JP", ["週間", "月間", "最新"], "週:"), ("ko-KR", ["주간", "월간", "최근"], "주간:"), ("pt-BR", ["Semana", "Mês", "Feed"], "Semana de"), ("en-ZW", ["Plglmorg", "Mrglp", "Murgm"], "Plglmorg mrgl")
                 })
        foreach (var engine in Enum.GetValues<Engine>())
            rows.Add(language, tabs, weekOf, engine);
        return rows;
    }

    private async Task OpenAsync(Engine engine, int width, string query = "", Func<IPage, Task>? before = null, string reader = "knows")
    {
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = width < 960 ? 844 : 800 }, HasTouch = width < 960 }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.GotoAsync("/Panel");
        if (before != null) await before(_page);
        await _page.GotoAsync($"{Week}?{reader}{query}", new PageGotoOptions { WaitUntil = before == null ? WaitUntilState.Load : WaitUntilState.DOMContentLoaded });
        _page.Request += (_, request) =>
        {
            if (request.Url.StartsWith("http://127.0.0.1", StringComparison.Ordinal) && !request.Url.Contains("/_blazor", StringComparison.Ordinal) && !request.Url.Contains("/fonts/", StringComparison.Ordinal)) _asked.Add(request.Url);
        };
    }

    private ILocator WeekTab => _page.Locator(".wk-line .piu-tabs > a").First;

    private ILocator LatestTab => _page.Locator(".wk-line .piu-tabs > a").Last;

    private Task TheReelRestsAsync() => _page.WaitForFunctionAsync("() => { const at = document.querySelector('.wk-bar .rail').scrollLeft; if (at !== window.stoodAt) Object.assign(window, { stoodAt: at, since: performance.now() }); return performance.now() - since > 700; }");

    private ILocator Chip(string name) => _page.Locator(".wk-who").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private Task ExpectAddressAsync(string query) => _page.WaitForFunctionAsync("query => { const [now, should] = [location.search, query].map(each => new URLSearchParams(each)); now.sort(); should.sort(); return `${now}` === `${should}`; }", query);
}
