using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class LatestTests(StorybookFixture storybook) : WeekTest(storybook)
{
    private const string You = "PlayerOne";

    private static readonly string[] Groups = ["Everyone", "Rivals", "Example Crew", "Quiet Crew"];

    private ILocator News => Latest.Locator(".piu-news:visible");

    private ILocator WholeWeek => Latest.GetByText("Show the whole week");

    private ILocator EveryRowOfTheMonth => Month.GetByText("Show all").Locator("visible=true");

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressOnAnEntryAndOnAKeyOpensItsBoardWithThatPlayersRowLitAndInSight(Engine engine)
    {
        await OpenAsync(engine, 390, "?knows&tab=latest");
        await WholeWeek.ClickAsync();
        await Page.EvaluateAsync("() => { window.lit = []; new MutationObserver(seen => { for (const { target } of seen) if (target.dataset.lit !== undefined) lit.push(target); }).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-lit'] }); }");

        foreach (var way in new[] { ".piu-news:not([data-run]):not([hidden]) .on >> nth=-1", ".piu-news:not([data-run]):not([hidden]) .on >> nth=0", ".piu-news[data-run] .one >> nth=-1" })
        {
            var link = Latest.Locator(way);
            var (chart, player) = (await link.EvaluateAsync<string>("link => new URL(link.href).searchParams.get('chart')"), await link.EvaluateAsync<string>("link => link.closest('.piu-news').querySelector('.piu-player > .name').textContent"));

            await link.ClickAsync();

            await Expect(Latest).ToBeHiddenAsync();
            await ExpectOpenAsync(chart);
            await Page.WaitForFunctionAsync("() => lit.length > 0");
            var row = await Page.EvaluateAsync<string>("""
                () => {
                    const row = lit.splice(0).at(-1), { top, bottom } = row.getBoundingClientRect(), under = document.elementFromPoint(innerWidth / 2, (top + bottom) / 2);
                    return [row.querySelector('.piu-player > .name').textContent, row.closest('.lies').dataset.key, top >= 0 && bottom <= innerHeight && row.contains(under) ? 'in sight' : `${top} to ${bottom}`, row.contains(document.activeElement) || document.activeElement.matches('h2 a') ? '' : 'no focus'].join(' ').trim();
                }
                """);
            Assert.Equal($"{player} {chart} in sight", row);
            await ExpectAddressAsync($"?knows=&chart={chart}");
            await LatestTab.ClickAsync();
            await Expect(Latest).ToBeVisibleAsync();
        }

        Assert.Empty(Asked);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public async Task TheWholeWeekComesWithoutTheServerWithTheFocusOnItsFirstEntryAndEachDayOnce()
    {
        await OpenAsync(Engine.Chrome, 390, "?visitor&tab=latest");
        var (first, days) = (await News.CountAsync(), await Latest.Locator("h2:visible").AllTextContentsAsync());
        Assert.Contains(days[0], (string[])["Today", "Yesterday"]);
        await Page.Context.SetOfflineAsync(true);

        await WholeWeek.ClickAsync();

        await Expect(WholeWeek).ToBeHiddenAsync();
        Assert.InRange(await News.CountAsync(), first + 1, 500);
        Assert.Equal(first, await Page.EvaluateAsync<int>("[...document.querySelectorAll('.wk-latest .piu-news')].filter(row => row.checkVisibility()).indexOf(document.activeElement.closest('.piu-news'))"));
        var moments = await Latest.Locator("time").EvaluateAllAsync<string[]>("times => times.filter(time => time.checkVisibility()).map(time => time.dateTime)");
        Assert.Equal(moments.OrderDescending(), moments);
        var names = await Latest.Locator("h2:visible").AllTextContentsAsync();
        Assert.Equal(names.Distinct(), names);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-015")]
    [Trait("Verifies", "WEEKPAGE-017")]
    [Trait("Verifies", "WEEKPAGE-018")]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WhileAGroupIsPickedNobodyFromOutsideItIsNamedWhetherTheRestWasOpenedBeforeThePickOrAfterIt(bool isOpenedFirst)
    {
        await OpenAsync(Engine.Chrome, 390, "?knows&idle&tab=latest");
        await Expect(WholeWeek).ToBeVisibleAsync();
        if (isOpenedFirst) await OpenTheRestAsync();

        foreach (var at in new[] { 1, 2, 3, 0 })
        {
            await Chip(Groups[at]).ClickAsync();
            if (!isOpenedFirst)
            {
                if (Groups[at] == "Quiet Crew") await Expect(WholeWeek).ToBeHiddenAsync();
                Assert.InRange(await News.CountAsync(), 1, 500);
                await OpenTheRestAsync();
            }

            Assert.Empty(await Page.EvaluateAsync<string[]>("""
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
            await ExpectNobodyFromOutsideIsAmongTheBestsFromBeforeAsync(Groups[at], isEveryone: !isOpenedFirst || at == 0);
            await ExpectNobodyFromOutsideIsInTheMonthAsync();
            await LatestTab.ClickAsync();
            if (!isOpenedFirst) await Page.ReloadAsync();
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-002")]
    [Trait("Verifies", "WEEKPAGE-018")]
    [Trait("Verifies", "WEEKPAGE-021")]
    public async Task AHandOnTheLadderTheReelTheBarsOrWhatCountsLeadsBackToTheBoardsAlsoToTheOneThatWasOpen()
    {
        await OpenAsync(Engine.Chrome, 1280, "?knows&tab=latest");
        await BackToTheBoardAsync(".wk-side .piu-deck .key[aria-selected=true]", "s21");
        await BackToTheBoardAsync(".wk-side [data-key=d20]", "d20");
        await LatestTab.ClickAsync();
        await Page.EvaluateAsync("document.activeElement.blur()");
        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectBoardAsync("s16");

        await MonthTab.ClickAsync();
        var counted = Page.Locator(".wk-counts:visible a");
        await Expect(counted).ToHaveCountAsync(6);
        Assert.DoesNotContain("WeeklyCharts", await counted.Last.GetAttributeAsync("href"));
        await counted.First.ClickAsync();
        await ExpectBoardAsync("s22");
        await Expect(Month).ToHaveCountAsync(0);
        Assert.Empty(Asked);

        await Page.SetViewportSizeAsync(390, 844);
        await BackToTheBoardAsync(".piu-activity > [data-key=d21]", "d21");
        await LatestTab.ClickAsync();
        await TheReelRestsAsync();
        var reel = (await Page.Locator(".wk-bar .rail").BoundingBoxAsync())!;
        var (x, y) = (reel.X + reel.Width / 2, reel.Y + reel.Height / 2);
        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x + 150, y, new MouseMoveOptions { Steps = 12 });
        await Page.Mouse.UpAsync();
        await Expect(Latest).ToBeHiddenAsync();

        async Task BackToTheBoardAsync(string press, string chart)
        {
            await LatestTab.ClickAsync();
            await Expect(Latest).ToBeVisibleAsync();
            await Page.Locator(press).ClickAsync();
            await ExpectBoardAsync(chart);
        }

        async Task ExpectBoardAsync(string chart)
        {
            await ExpectOpenAsync(chart);
            await Expect(Now).ToBeVisibleAsync();
            await Expect(Latest).ToBeHiddenAsync();
            await ExpectAddressAsync($"?knows=&chart={chart}");
        }
    }

    private async Task OpenTheRestAsync()
    {
        if (await WholeWeek.IsVisibleAsync()) await WholeWeek.ClickAsync();
        await Page.EvaluateAsync("() => { for (const by of document.querySelectorAll('.wk-boards .piu-earlier:not([hidden]) > button:not([hidden])')) by.click(); }");
        await MonthTab.ClickAsync();
        if (await EveryRowOfTheMonth.CountAsync() > 0) await EveryRowOfTheMonth.ClickAsync();
        await LatestTab.ClickAsync();
    }

    private async Task ExpectNobodyFromOutsideIsAmongTheBestsFromBeforeAsync(string group, bool isEveryone)
    {
        var boards = await Page.EvaluateAsync<string[][]>("""
            () => [...document.querySelectorAll('.wk-boards .lies .piu-earlier')].filter(older => !older.hidden).map(older => {
                const lines = [...older.querySelectorAll(':scope > ul > li')].filter(line => getComputedStyle(line).display !== 'none'), scores = lines.map(line => +line.querySelector('.piu-score > .n').textContent.replaceAll(',', ''));
                return [scores.every((score, at) => at === 0 || score <= scores[at - 1]) ? 'highest first' : scores.join(), ...lines.map(line => line.querySelector('.name').textContent)];
            })
            """);
        Assert.NotEmpty(boards);
        Assert.All(boards, board =>
        {
            var expected = OpenWeekPage.NamesFromBefore(group);
            Assert.Equal("highest first", board[0]);
            Assert.Empty(board.Skip(1).Except([.. expected, You]));
            if (isEveryone) Assert.Equal(expected.Order(), board.Skip(1).Where(name => name != You).Order());
        });
    }

    private async Task ExpectNobodyFromOutsideIsInTheMonthAsync()
    {
        await MonthTab.ClickAsync();
        Assert.Empty(await Page.EvaluateAsync<string[]>("""
            () => {
                const id = JSON.parse(document.querySelector('.wk-who').dataset.groups)[[...document.querySelectorAll('.wk-who a')].findIndex(chip => chip.ariaCurrent)].id, isIn = row => `${row.dataset.whose ?? id} ${row.dataset.else ?? ''}`.split(' ').includes(id);
                const inside = new Set([...document.querySelectorAll('.wk-month .row')].filter(isIn).map(row => row.querySelector('.piu-player > .name').textContent));
                return [...document.querySelectorAll('[data-pane=month] :is(.row .piu-player > .name, .story b[translate=no], .led > span)')].filter(name => !name.closest('[data-whose][hidden]')).map(name => name.textContent).filter(name => !inside.has(name));
            }
            """));
        var places = await Month.Locator(".piu-board > .row:visible .place:visible").AllTextContentsAsync();
        Assert.Equal(Enumerable.Range(1, places.Count).Select(place => $"{place}"), places);
        await Expect(Month.Locator(".lead > small:visible")).ToHaveTextAsync($"of {places.Count}");
    }
}
