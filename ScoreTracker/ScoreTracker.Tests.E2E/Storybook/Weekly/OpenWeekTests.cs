using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class OpenWeekTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string Week = "/OpenWeek";

    private readonly List<string> _broken = [];
    private readonly List<string> _asked = [];
    private IPage _page = null!;

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    private ILocator All => _page.Locator("#wk-all:modal");

    private ILocator Unseen => _page.Locator("#wk-unseen:modal");

    private ILocator Bar => _page.Locator(".wk-bar");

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
    [Trait("Verifies", "WEEKPAGE-001")]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneTheOpenBoardShowsItsNameHowManyPlayersAndSixRowsOverTheReel(Engine engine)
    {
        await OpenAsync(engine, 390, 700);

        await Expect(Now.Locator(".piu-eyebrow")).ToHaveTextAsync(new Regex("^17 players, [0-9] since yesterday$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await Expect(Now.Locator("h2")).ToContainTextAsync("Digitalis");
        var seen = await _page.EvaluateAsync<int>("""
            () => {
                const [bar, menu] = ['.wk-bar', '[data-panel=slots]'].map(part => document.querySelector(part).getBoundingClientRect());
                if (Math.abs(bar.bottom - menu.top) > .5) return -1;
                return [...document.querySelectorAll('.wk-boards [data-pos=now] .row')].filter(row => row.getBoundingClientRect().bottom <= bar.top).length;
            }
            """);
        Assert.InRange(seen, 6, 17);
        await Expect(_page.Locator(".wk-side")).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome, "")]
    [InlineData(Engine.Safari, "")]
    [InlineData(Engine.Chrome, "?mix=rise")]
    [InlineData(Engine.Safari, "?mix=rise")]
    public async Task OnAnUnfoldedPhoneEveryChartIsInViewLeftOfTheOpenBoard(Engine engine, string mix)
    {
        await OpenAsync(engine, 750, 740, mix);

        await Expect(Bar).ToBeHiddenAsync();
        var hidden = await _page.EvaluateAsync<string[]>("""
            () => {
                const at = part => document.querySelector(part).getBoundingClientRect(), side = document.querySelector('.wk-side');
                const [bar, menu, board] = ['[data-panel=bar]', '[data-panel=slots]', '.wk-boards [data-pos=now]'].map(at);
                return [...side.querySelectorAll('.piu-deck .key')].filter(key => { const own = key.getBoundingClientRect(); return own.top < bar.bottom || own.bottom > menu.top || own.right > board.left; }).map(key => key.dataset.key)
                    .concat(side.scrollHeight > side.clientHeight + 1 ? ['it scrolls'] : []);
            }
            """);
        Assert.Empty(hidden);
        await Expect(_page.Locator(".wk-side .piu-deck .key")).ToHaveCountAsync(mix == "" ? 37 : 35);
        await Expect(_page.Locator(".wk-side .piu-deck .key").Last).ToContainTextAsync("Daily Step");
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome, 750, 740, "")]
    [InlineData(Engine.Safari, 750, 740, "")]
    [InlineData(Engine.Chrome, 750, 653, "")]
    [InlineData(Engine.Safari, 750, 653, "")]
    [InlineData(Engine.Chrome, 750, 740, "?maintains")]
    [InlineData(Engine.Chrome, 750, 653, "?maintains&monday&knows")]
    [InlineData(Engine.Chrome, 750, 653, "?tallest")]
    [InlineData(Engine.Safari, 750, 653, "?tallest")]
    public async Task UnfoldedOnlyTheBoardsSideScrollsAndTheTitleTheHeadsAndTheChartsHoldStill(Engine engine, int width, int height, string query)
    {
        await OpenAsync(engine, width, height, query);

        var moved = await _page.EvaluateAsync<string[]>("""
            async () => {
                const side = document.querySelector('.wk-side'), parts = ['.wk-name > h1', '.wk-side .side', '.wk-side .lines > .key', '.wk-side [data-key=daily]', '.wk-side .foot'].map(part => document.querySelector(part));
                const where = () => parts.map(part => { const at = part.getBoundingClientRect(); return `${Math.round(at.top)} to ${Math.round(at.bottom)}`; }).join(', '), from = where(), end = document.documentElement.scrollHeight - innerHeight, seen = [];
                for (const y of [4, 12, 30, 60, end / 2, end]) { scrollTo(0, y); await new Promise(requestAnimationFrame); await new Promise(requestAnimationFrame); if (where() !== from) seen.push(`at ${y}: ${where()}, not ${from}`); }
                return [...seen, ...side.scrollHeight > side.clientHeight + 1 ? ['the charts scroll by themselves'] : [], ...parts.at(-1).getBoundingClientRect().bottom > document.querySelector('[data-panel=slots]').getBoundingClientRect().top ? ['the button is under the menu'] : [], ...end < 200 ? [`the page ends at ${end}`] : []];
            }
            """);

        Assert.Empty(moved);
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task UnfoldedTheTitleStaysOverTheHeadsOfTheLadder(string language, Engine engine)
    {
        await OpenAsync(engine, 750, 740, $"?language={language}");

        foreach (var (width, height) in new[] { (750, 740), (750, 653), (600, 740), (600, 653) })
        {
            await _page.SetViewportSizeAsync(width, height);
            Assert.Equal((width, height, ""), (width, height, await _page.EvaluateAsync<string>("""
                () => {
                    const at = part => document.querySelector(part).getBoundingClientRect(), [title, left, heads] = ['.wk-name > h1', '.wk-name > p', '.wk-side .side'].map(at), low = Math.max(title.bottom, left.bottom);
                    return low > heads.top + 1 ? `it ends at ${low}, the heads begin at ${heads.top}` : '';
                }
                """)));
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneTheBarIsRightUnderTheBoardAtTheEndOfThePage(Engine engine)
    {
        await OpenAsync(engine, 390, 844);

        await _page.EvaluateAsync("scrollTo(0, document.documentElement.scrollHeight)");

        await _page.WaitForFunctionAsync("""
            () => {
                const [board, bar, menu] = ['.wk-boards [data-pos=now] > .piu-openboard', '.wk-bar', '[data-panel=slots]'].map(part => document.querySelector(part).getBoundingClientRect()), gap = bar.top - board.bottom;
                return Math.abs(bar.bottom - menu.top) < 1 && gap >= 8 && gap <= 24;
            }
            """);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFingerDownTheLadderOpensEachChartAndFramesOnlyTheOpenOne(Engine engine)
    {
        await OpenAsync(engine, 750, 740);

        var seen = await _page.EvaluateAsync<string[]>("""
            async () => {
                const lines = document.querySelector('.wk-side .lines'), keyOf = id => lines.querySelector(`[data-key=${id}]`), open = () => lines.querySelector('[aria-selected=true]').dataset.key, seen = [];
                const send = (type, id) => { const at = keyOf(id).getBoundingClientRect(); keyOf(id).dispatchEvent(new PointerEvent(type, { bubbles: true, cancelable: true, pointerId: 7, pointerType: 'touch', isPrimary: true, clientX: at.left + at.width / 2, clientY: at.top + at.height / 2 })); };
                const look = () => seen.push(`${open()}, ${lines.querySelectorAll('.key:focus-visible').length} ringed, ${document.activeElement.dataset.key} in focus`);
                send('pointerdown', 'd20'); look(); for (const id of ['d19', 'd18', 'd17', 'd16']) { send('pointermove', id); await new Promise(requestAnimationFrame); } look(); send('pointerup', 'd16'); look();
                return seen;
            }
            """);

        Assert.Equal(["d20, 0 ringed, d20 in focus", "d16, 0 ringed, d16 in focus", "d16, 0 ringed, d16 in focus"], seen);
        await ExpectOpenAsync("d16");
        await _page.Keyboard.PressAsync("ArrowUp");
        await ExpectOpenAsync("d17");
        await Expect(_page.Locator(".wk-side .lines > .key:focus-visible")).ToHaveAttributeAsync("data-key", "d17");
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThereIsAlwaysExactlyOneDeckAndThePageNeverScrollsSidewaysAndFrom960TheTitleGoesOverBoth(Engine engine)
    {
        await OpenAsync(engine, 360, 700);

        foreach (var width in new[] { 360, 390, 599, 600, 750, 959, 960, 1280, 1600 })
        {
            await _page.SetViewportSizeAsync(width, 740);
            var looks = await _page.EvaluateAsync<string>("""
                () => {
                    const at = part => document.querySelector(part).getBoundingClientRect(), [head, side, boards] = ['.wk-head', '.wk-side', '.wk-boards'].map(at);
                    const seen = ['.wk-bar', '.wk-side'].filter(part => document.querySelector(part).checkVisibility()).join(' and ');
                    return `${seen}${document.documentElement.scrollWidth > innerWidth ? ', scrolls sideways' : ''}${head.width > 0 && head.bottom < Math.min(side.top || Infinity, boards.top) ? ', title over all' : ''}`;
                }
                """);
            Assert.Equal((width, width < 600 ? ".wk-bar, title over all" : width < 960 ? ".wk-side" : ".wk-side, title over all"), (width, looks));
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EveryChartOpensWithoutAskingTheServerByAPressAnArrowKeyAndTheTwoArrowsOnTheBoard(Engine engine)
    {
        await OpenAsync(engine, 1280, 800);
        await ExpectOpenAsync("s21");

        await _page.Locator(".wk-side [data-key=d16]").ClickAsync();
        await ExpectOpenAsync("d16");
        await _page.Keyboard.PressAsync("ArrowRight");
        await ExpectOpenAsync("s15");
        await Now.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Next chart" }).ClickAsync();
        await ExpectOpenAsync("d15");
        await _page.Keyboard.PressAsync("Enter");
        await ExpectOpenAsync("s14");
        await Now.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Previous chart" }).ClickAsync();

        await ExpectOpenAsync("d15");
        Assert.Empty(_asked);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheAddressSaysWhatIsOpenAReloadKeepsItAndOneBackLeavesThePage(Engine engine)
    {
        await OpenAsync(engine, 1280, 800, "?mix=phoenix-2");
        await ExpectAddressAsync("?mix=phoenix-2&chart=s21");

        await _page.Locator(".wk-side [data-key=d20]").ClickAsync();
        await ExpectAddressAsync("?mix=phoenix-2&chart=d20");
        await _page.Locator(".wk-side [data-key=coop3]").ClickAsync();
        await ExpectAddressAsync("?mix=phoenix-2&chart=coop3");
        await _page.ReloadAsync();
        await ExpectOpenAsync("coop3");

        await _page.GoBackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AChartPickedFromAllChartsOpensClosesTheListAndOneBackStillLeavesThePage(Engine engine)
    {
        await OpenAsync(engine, 390, 844, "?connects");

        await PickFromTheListAsync("s24");
        await ExpectAddressAsync("?connects=&chart=s24");
        await PickFromTheListAsync("d17");
        await ExpectAddressAsync("?connects=&chart=d17");

        await _page.GoBackAsync();
        await ExpectToHaveLeftAsync();
        Assert.Empty(_asked.Where(address => address.Contains("OpenWeek", StringComparison.Ordinal)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackClosesTheListOfAllChartsAndTheChartStaysThatWasOpenedInIt(Engine engine)
    {
        await OpenAsync(engine, 390, 844, "?connects");
        await PickFromTheListAsync("s24");
        await ExpectAddressAsync("?connects=&chart=s24");

        await OpenTheListAsync();
        await All.Locator("[data-key=s24]").PressAsync("ArrowRight");
        await ExpectOpenAsync("d24");
        await _page.EvaluateAsync("history.back()");

        await Expect(All).ToHaveCountAsync(0);
        await ExpectAddressAsync("?connects=&chart=d24");
        await ExpectOpenAsync("d24");
        await _page.EvaluateAsync("history.back()");
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome, ".wk-bar .piu-activity")]
    [InlineData(Engine.Safari, ".wk-bar .piu-activity")]
    [InlineData(Engine.Chrome, ".wk-bar .rail")]
    [InlineData(Engine.Safari, ".wk-bar .rail")]
    [InlineData(Engine.Chrome, ".wk-pull")]
    [InlineData(Engine.Safari, ".wk-pull")]
    public async Task APullOnTheBarBringsUpAllChartsAndPressesNothing(Engine engine, string from)
    {
        await OpenAsync(engine, 390, 844);
        if (from != ".wk-pull") await PullUpAsync(from, 15);
        await PullUpAsync(from, 60, aside: 40);
        await Expect(All).ToHaveCountAsync(0);

        await _page.EvaluateAsync("() => { window.pressed = 0; document.addEventListener('click', () => window.pressed++); }");
        await PullUpAsync(from, 60);

        await Expect(All).ToBeVisibleAsync();
        await Expect(All.Locator("h2")).ToHaveTextAsync("36 charts");
        Assert.Equal(0, await _page.EvaluateAsync<int>("window.pressed"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-002")]
    public async Task AFingerThatPullsTheReelUpBringsUpAllChartsAndOneThatPullsItSidewaysRollsIt()
    {
        await OpenAsync(Engine.Chrome, 390, 844);
        var reel = (await _page.Locator(".wk-bar .rail").BoundingBoxAsync())!;
        var hand = await _page.Context.NewCDPSessionAsync(_page);

        await DragAsync(-140, 0);
        await _page.WaitForFunctionAsync("() => document.querySelector('.wk-boards [data-pos=now]').dataset.key !== 's21'");
        await Expect(All).ToHaveCountAsync(0);
        await DragAsync(0, -70);
        await Expect(All).ToBeVisibleAsync();
        return;

        async Task DragAsync(float x, float y)
        {
            var (fromX, fromY) = (reel.X + 300, reel.Y + 30);
            await TouchAsync("touchStart", fromX, fromY);
            for (var i = 1; i <= 10; i++) await TouchAsync("touchMove", fromX + x * i / 10, fromY + y * i / 10);
            await TouchAsync("touchEnd");
        }

        Task TouchAsync(string type, float? x = null, float? y = null) => hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
        {
            ["type"] = type, ["touchPoints"] = x == null ? Array.Empty<object>() : [new Dictionary<string, object> { ["x"] = x.Value, ["y"] = y!.Value }]
        });
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheReelFollowsTheMenuDownAndUpAndYourRowStaysRightAboveIt(Engine engine)
    {
        await OpenAsync(engine, 390, 480);
        const string gaps = """
            () => {
                const at = part => document.querySelector(part).getBoundingClientRect(), [bar, you] = ['.wk-bar', '.wk-boards [data-pos=now] [data-mark=you]'].map(at);
                return `${Math.round(innerHeight - bar.bottom)} ${Math.round(bar.top - you.bottom)}`;
            }
            """;
        await _page.WaitForFunctionAsync($"() => ({gaps})() === '54 0'");

        await _page.EvaluateAsync("async () => { for (const y of [10, 20, 30]) { scrollTo(0, y); await new Promise(requestAnimationFrame); await new Promise(requestAnimationFrame); } }");
        await _page.WaitForFunctionAsync($"() => ({gaps})() === '0 0'");

        await _page.EvaluateAsync("scrollTo(0, 0)");
        await _page.WaitForFunctionAsync($"() => ({gaps})() === '54 0'");
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutScriptsTheBoardsStandOneUnderTheOther(Engine engine)
    {
        await OpenAsync(engine, 390, 844, runsScripts: false);

        var boards = _page.Locator(".wk-boards .piu-openboard");
        await Expect(boards).ToHaveCountAsync(37);
        var tops = new List<float>();
        foreach (var at in new[] { 0, 1, 10, 35 })
        {
            await Expect(boards.Nth(at)).ToBeVisibleAsync();
            tops.Add((await boards.Nth(at).BoundingBoxAsync())!.Y);
        }

        Assert.Equal(tops.Order(), tops);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task UntilThePageIsConnectedAChartsNameLeadsToItsPage(Engine engine)
    {
        await OpenAsync(engine, 390, 844);

        await Now.Locator("h2 > a").ClickAsync();

        await Expect(_page).ToHaveURLAsync(new Regex("/Chart/[0-9a-f-]{36}$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BeforeTheFirstDrawThePageSaysWhenTheChartsPostAndHasNoReel(Engine engine)
    {
        await OpenAsync(engine, 390, 844, "?undrawn");

        await Expect(_page.GetByText("This week's charts post Monday at midnight ET.")).ToBeVisibleAsync();
        await Expect(_page.Locator(".piu-deck, .piu-openboard")).ToHaveCountAsync(0);
        await _page.Mouse.ClickAsync(200, 700);
        await ExpectAddressAsync("?undrawn");
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-008")]
    [InlineData(Engine.Chrome, "#daily", "daily")]
    [InlineData(Engine.Safari, "#daily", "daily")]
    [InlineData(Engine.Chrome, "#history", "daily")]
    [InlineData(Engine.Safari, "#history", "daily")]
    [InlineData(Engine.Chrome, "?chart=daily", "daily")]
    [InlineData(Engine.Safari, "?chart=daily", "daily")]
    [InlineData(Engine.Chrome, "?stepless#daily", "s21")]
    [InlineData(Engine.Safari, "?stepless#daily", "s21")]
    [InlineData(Engine.Chrome, "?stepless&chart=daily", "s21")]
    [InlineData(Engine.Safari, "?stepless&chart=daily", "s21")]
    public async Task TheOldAddressesOfTheDailyStepOpenItsBoardAndTheAddressSaysSo(Engine engine, string query, string open)
    {
        await OpenAsync(engine, 390, 844, query);

        await ExpectOpenAsync(open);
        await Expect(Now.Locator("h2")).ToBeInViewportAsync();
        await Expect(_page.Locator(".wk-bar .piu-deck .key[aria-selected=true]")).ToHaveAttributeAsync("data-key", open);
        await ExpectAddressAsync($"?{(query.Contains("stepless", StringComparison.Ordinal) ? "stepless=&" : "")}chart={open}");
        await _page.GoBackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [Trait("Verifies", "WEEKPAGE-008")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheDailyStepComesAfterTheLastChartAndNothingAfterIt(Engine engine)
    {
        await OpenAsync(engine, 1280, 800, "?limbo&chart=coop3");

        await _page.Keyboard.PressAsync("ArrowRight");
        await ExpectOpenAsync("daily");
        await Expect(Now.Locator(".stage .piu-eyebrow")).ToContainTextAsync("Limbo Day, lowest pass wins");
        await Expect(Now.Locator(".wk-steps li")).ToHaveCountAsync(14);
        await _page.Keyboard.PressAsync("ArrowRight");
        await _page.Keyboard.PressAsync("ArrowLeft");
        await ExpectOpenAsync("coop3");
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-012")]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 390)]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Safari, 1280)]
    public async Task AWeekPickedOpensByItsAddressAndBackShowsTheOneThePageIsAbout(Engine engine, int width)
    {
        await OpenAsync(engine, width, 844, "?week=2026-12-07&chart=d23");
        var picker = _page.GetByLabel("Week of");
        await Expect(picker).ToHaveValueAsync("30 Nov");
        await Expect(_page.Locator(".wk-name")).ToContainTextAsync("Finished");
        await Expect(picker.Locator("option")).ToHaveCountAsync(10);
        Assert.True((await picker.BoundingBoxAsync())!.Width > 80);

        await picker.SelectOptionAsync("23 Nov");
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?week=2026-11-30$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await _page.WaitForLoadStateAsync();

        await _page.GoBackAsync();
        await ExpectAddressAsync("?week=2026-12-07&chart=d23");
        await Expect(picker).ToHaveValueAsync("30 Nov");
        await picker.SelectOptionAsync(new SelectOptionValue { Index = 0 });
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-017")]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheAddressOfTheChartsNotYetFeaturedOpensThemOverTheBoardAndClosingItLeavesTheBoards(Engine engine)
    {
        await OpenAsync(engine, 1280, 800, "?connects&pool=1&chart=d20");

        await Expect(Unseen.Locator("[data-for] .piu-chartrow").First).ToBeVisibleAsync();
        await Expect(Unseen.Locator(".piu-folderpicker .what > b")).ToHaveTextAsync("D20");
        await ExpectAddressAsync("?connects=&chart=d20&pool=1");
        await _page.ReloadAsync();
        await Expect(Unseen).ToBeVisibleAsync();
        await ExpectAddressAsync("?connects=&chart=d20&pool=1");

        await _page.Keyboard.PressAsync("Escape");
        await Expect(Unseen).ToHaveCountAsync(0);
        await ExpectAddressAsync("?connects=&chart=d20");
        await _page.EvaluateAsync("history.back()");
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-017")]
    [Trait("Verifies", "WEEKPAGE-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheyOpenBeforeTheFirstDrawTooAndUntilThePageIsConnectedTheirShapesStandThere(Engine engine)
    {
        await OpenAsync(engine, 390, 844, "?undrawn&pool=1");

        await Expect(Unseen.Locator(".piu-loading[data-load=first]")).ToBeVisibleAsync();
        await ExpectAddressAsync("?undrawn=&pool=1");
        await _page.EvaluateAsync("history.back()");
        await Expect(Unseen).ToHaveCountAsync(0);
        await ExpectAddressAsync("?undrawn=");
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-017")]
    [InlineData(Engine.Chrome, 390, 844)]
    [InlineData(Engine.Safari, 390, 844)]
    [InlineData(Engine.Chrome, 750, 653)]
    [InlineData(Engine.Safari, 750, 653)]
    public async Task TheyComeALevelAtATimeFromTheOpenChartsOnAndTheBoardBehindThemStays(Engine engine, int width, int height)
    {
        await OpenAsync(engine, width, height, "?connects&pool=1&chart=d25");
        var (level, many, rows) = (Unseen.Locator(".piu-folderpicker .what > b"), Unseen.Locator(".wk-pool > p"), Unseen.Locator("[data-for] .piu-chartrow"));
        await Expect(level).ToHaveTextAsync("D25");
        await Expect(many).ToHaveTextAsync("73 charts");
        await Expect(rows).ToHaveCountAsync(73);
        await Unseen.Locator(".body").EvaluateAsync("body => { body.scrollTop = 900; }");
        await Expect(many).ToBeInViewportAsync();

        await Unseen.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Next: D26" }).ClickAsync();
        await Expect(many).ToHaveTextAsync("40 charts");
        await Expect(rows).ToHaveCountAsync(40);
        await _page.WaitForFunctionAsync("() => document.querySelector('#wk-unseen .body').scrollTop < 2");

        await level.ClickAsync();
        await Unseen.Locator(".piu-folders .types label").First.ClickAsync();
        await Unseen.Locator(".lv[data-folder=s24]").ClickAsync();
        await Expect(many).ToHaveTextAsync("30 charts");
        await Expect(rows.First).ToContainTextAsync("Single 24");
        await ExpectOpenAsync("d25");
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AllChartsByNameLeadToThemAndBackClosesThemOnTheChartThatWasOpenedLast(Engine engine)
    {
        await OpenAsync(engine, 390, 844, "?connects");
        await PickFromTheListAsync("s24");
        await ExpectAddressAsync("?connects=&chart=s24");
        await OpenTheListAsync();

        await All.Locator(".foot button").ClickAsync();
        await Expect(All).ToHaveCountAsync(0);
        await Expect(Unseen.Locator("[data-for] .piu-chartrow").First).ToBeVisibleAsync();
        await ExpectAddressAsync("?connects=&chart=s24&pool=1");
        await _page.EvaluateAsync("history.back()");

        await Expect(Unseen).ToHaveCountAsync(0);
        await ExpectAddressAsync("?connects=&chart=s24");
        await ExpectOpenAsync("s24");
        await _page.EvaluateAsync("history.back()");
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "NAV-029")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, true)]
    public async Task BackClosesTheSitesMenuAndOnlyTheNextOneLeavesThePage(Engine engine, bool hadTheMenuOpenBefore)
    {
        await OpenAsync(engine, 390, 844, "?connects");
        var (opens, sheet) = (_page.Locator("[data-panel=open]"), _page.Locator("[data-panel=sheet]"));
        if (hadTheMenuOpenBefore)
        {
            await opens.ClickAsync();
            await Expect(sheet).ToBeVisibleAsync();
            await _page.EvaluateAsync("history.back()");
            await Expect(sheet).ToBeHiddenAsync();
            await opens.ClickAsync();
            await sheet.Locator("[data-panel=back]").ClickAsync();
            await Expect(sheet).ToBeHiddenAsync();
            await _page.Locator(".wk-bar .key[data-key=d21]").ClickAsync();
        }
        else await PickFromTheListAsync("d21");

        await ExpectAddressAsync("?connects=&chart=d21");
        await opens.ClickAsync();
        await Expect(sheet).ToBeVisibleAsync();

        await _page.EvaluateAsync("history.back()");
        await Expect(sheet).ToBeHiddenAsync();
        await ExpectAddressAsync("?connects=&chart=d21");
        await ExpectOpenAsync("d21");
        await _page.EvaluateAsync("history.back()");
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task NothingIsCutInTheHeadOrUnderTheDailyStepAndEachOfItsDaysIsOneLine(string language, Engine engine)
    {
        await OpenAsync(engine, 360, 740, $"?limbo&chart=daily&language={language}");

        foreach (var (query, widths) in new[] { ("", new[] { 360, 390, 600, 750, 960, 1280 }), ("&week=2026-12-07", [360, 600, 960]) })
        {
            if (query.Length > 0) await StorybookFixture.OpenWithItsStylesAsync(_page, () => _page.GotoAsync($"{Week}?language={language}{query}"));
            foreach (var width in widths)
            {
                await _page.SetViewportSizeAsync(width, 740);
                Assert.Equal((width, ""), (width, string.Join(", ", await _page.EvaluateAsync<string[]>("""
                    () => [...document.querySelectorAll('.wk-head :is(h1, p, select, label), .wk-side .foot .label, [data-pos=now] .wk-steps :is(h3, .on, small, li)')]
                        .filter(part => part.checkVisibility() && part.clientWidth > 1 && (part.scrollWidth > part.clientWidth + 1 || part.matches('li, .on, small') && part.scrollHeight > 44))
                        .map(part => `${part.textContent.trim()}: ${part.scrollWidth} in ${part.clientWidth}, ${part.scrollHeight} high`)
                        .concat(document.documentElement.scrollWidth > innerWidth ? ['it scrolls sideways'] : [])
                    """))));
            }
        }
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public async Task NothingIsCutInTheListOfAllChartsOnANarrowPhone(string language, Engine engine)
    {
        await OpenAsync(engine, 360, 740, $"?language={language}");
        await OpenTheListAsync();
        await _page.EvaluateAsync("() => { for (const says of document.querySelectorAll('#wk-all .key small')) says.textContent = says.textContent.replace(/\\d(?=\\D\\d{3}(?!\\d))/, '87'); }");

        Assert.Empty(await _page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('#wk-all :is(.piu-h2, .piu-eyebrow, .side, .side > .many, .key small, .key .facts, [data-key=daily] > .name, [data-key=daily] > .name > .gives)')]
                .filter(part => part.scrollWidth > part.clientWidth + 1 && getComputedStyle(part).display !== 'inline').map(part => `${part.textContent}: ${part.scrollWidth} in ${part.clientWidth}`)
            """));
        Assert.Equal(360, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task InTheLadderEveryBubbleIsInTheMiddleAndNothingRunsOutOfItsLine(Engine engine)
    {
        await OpenAsync(engine, 600, 740, "?knows");

        foreach (var width in new[] { 600, 750, 960, 1280 })
        {
            await _page.SetViewportSizeAsync(width, 740);
            Assert.Equal((width, ""), (width, string.Join(", ", await _page.EvaluateAsync<string[]>("""
                () => [...document.querySelectorAll('.wk-side .lines > .key')].flatMap(key => {
                    const own = key.getBoundingClientRect(), parts = [...key.children].filter(part => !part.matches('.piu-hide') && part.checkVisibility()).map(part => [part, part.getBoundingClientRect()]);
                    const [, bubble] = parts.find(([part]) => part.matches('.piu-bubble')), gap = key.dataset.t === 's' ? own.right - bubble.right : bubble.left - own.left;
                    return [...gap > 8 ? [`the bubble of ${key.dataset.key} is ${gap} from the middle`] : [], ...parts.filter(([, at]) => at.left < own.left - .5 || at.right > own.right + .5).map(([part]) => `${part.className} of ${key.dataset.key} runs out`)];
                })
                """))));
        }
    }

    [Theory]
    [Trait("Verifies", "HMLIST-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABubbleGlowsInEveryDeckAlsoWhenTheGroupThatIsPickedSwitchesItsChartOff(Engine engine)
    {
        const string glows = "s26 d24 s21 s19 d18 d16";
        foreach (var (group, off) in new[] { ("", 0), ("&who=rivals", 2) })
        {
            await (_page?.CloseAsync() ?? Task.CompletedTask);
            await OpenAsync(engine, 390, 740, $"?knows{group}");

            foreach (var deck in new[] { ".wk-side", ".wk-bar", "#wk-all" })
                Assert.Equal((group, deck, glows), (group, deck, await _page!.EvaluateAsync<string>("deck => [...document.querySelectorAll(`${deck} .piu-deck .key`)].filter(key => (getComputedStyle(key.querySelector('img.piu-bubble')).filter.match(/drop-shadow/g) ?? []).length > 1).map(key => key.dataset.key).join(' ')", deck)));
            Assert.Equal(off, await _page!.Locator("#wk-all .key:is([data-is=off], [data-off]) img.piu-bubble[data-glow]").CountAsync());
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task InTheListOfAllChartsANameAloneStandsAtTheHeightOfItsBubble(Engine engine)
    {
        await OpenAsync(engine, 390, 740, "?week=2026-12-07");
        await OpenTheListAsync();

        Assert.Equal("", await _page.EvaluateAsync<string>("""
            () => {
                const middle = part => { const at = part.getBoundingClientRect(); return (at.top + at.bottom) / 2; }, alone = [...document.querySelectorAll('#wk-all .lines > .key')].filter(key => !key.querySelector('small:not([hidden])'));
                return alone.length < 10 ? `only ${alone.length} names stand alone` : alone.filter(key => ['.piu-bubble', '.name > span', '.facts'].some(part => Math.abs(middle(key.querySelector(part)) - middle(key)) > 1.5)).map(key => key.dataset.key).join(' ');
            }
            """));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 390)]
    [InlineData(Engine.Chrome, 750)]
    [InlineData(Engine.Safari, 750)]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Safari, 1280)]
    public async Task NoLetterOfANameIsCutBelowInTheListOfCharts(Engine engine, int width)
    {
        await OpenAsync(engine, width, 740);
        if (width < 600) await OpenTheListAsync();

        Assert.Equal("37 names, cut: ", await _page.EvaluateAsync<string>("""
            async () => {
                await document.fonts.ready;
                const names = [...document.querySelectorAll('.lines > .key > .name')].filter(name => name.checkVisibility()), words = document.createRange();
                const cut = names.filter(name => { words.selectNodeContents(name.firstElementChild); return [name, ...name.querySelectorAll('.gives')].some(box => words.getClientRects()[0].bottom > box.getBoundingClientRect().bottom + .5); });
                return `${names.length} names, cut: ${cut.map(name => name.textContent)}`;
            }
            """));
    }

    public static TheoryData<string, Engine> Languages()
    {
        var rows = new TheoryData<string, Engine>();
        foreach (var language in new[] { "en-US", "es-ES", "es-MX", "fr-FR", "it-IT", "ja-JP", "ko-KR", "pt-BR", "en-ZW" })
        foreach (var engine in Enum.GetValues<Engine>())
            rows.Add(language, engine);
        return rows;
    }

    private async Task OpenAsync(Engine engine, int width, int height, string query = "", bool runsScripts = true)
    {
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height }, HasTouch = width < 960, JavaScriptEnabled = runsScripts
        }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.GotoAsync("/Panel");
        if (runsScripts) await StorybookFixture.OpenWithItsStylesAsync(_page, () => _page.GotoAsync(Week + query));
        else await _page.GotoAsync(Week + query);
        _page.Request += (_, request) =>
        {
            if (request.Url.StartsWith("http://127.0.0.1", StringComparison.Ordinal) && !request.Url.Contains("/_blazor", StringComparison.Ordinal)) _asked.Add(request.Url);
        };
    }

    private async Task OpenTheListAsync()
    {
        await _page.Locator(".wk-pull").ClickAsync();
        await _page.WaitForFunctionAsync("() => history.state?.piuDialog !== undefined && document.querySelector('#wk-all:modal')?.contains(document.activeElement)");
    }

    private async Task PickFromTheListAsync(string chart)
    {
        await OpenTheListAsync();
        await All.Locator($"[data-key={chart}]").ClickAsync();
        await Expect(All).ToHaveCountAsync(0);
        await ExpectOpenAsync(chart);
    }

    private async Task PullUpAsync(string from, float by, float aside = 0)
    {
        var box = (await _page.Locator(from).BoundingBoxAsync())!;
        var (x, y) = (box.X + box.Width / 2, box.Y + box.Height / 2);
        await _page.Mouse.MoveAsync(x, y);
        await _page.Mouse.DownAsync();
        await _page.Mouse.MoveAsync(x + aside, y - by, new MouseMoveOptions { Steps = 12 });
        await _page.Mouse.UpAsync();
    }

    private Task ExpectOpenAsync(string chart) => Expect(Now).ToHaveAttributeAsync("data-key", chart);

    private Task ExpectAddressAsync(string query) => Expect(_page).ToHaveURLAsync(new Regex($"{Regex.Escape(Week + query)}$", RegexOptions.None, TimeSpan.FromSeconds(1)));

    private Task ExpectToHaveLeftAsync() => Expect(_page).ToHaveURLAsync(new Regex("/Panel$", RegexOptions.None, TimeSpan.FromSeconds(1)));
}
