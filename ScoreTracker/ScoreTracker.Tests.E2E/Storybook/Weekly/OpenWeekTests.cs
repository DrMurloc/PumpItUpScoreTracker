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

        await Expect(Now.Locator(".piu-eyebrow")).ToHaveTextAsync("17 players");
        await Expect(Now.Locator("h2")).ToContainTextAsync("Digitalis");
        var seen = await _page.EvaluateAsync<int>("""
            () => {
                const [bar, menu] = ['.wk-bar', '[data-panel=slots]'].map(part => document.querySelector(part).getBoundingClientRect());
                if (Math.abs(bar.bottom - menu.top) > .5) return -1;
                return [...document.querySelectorAll('.wk-boards [data-pos=now] .row')].filter(row => row.getBoundingClientRect().bottom <= bar.top - 16).length;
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
                return [...side.querySelectorAll('.key')].filter(key => { const own = key.getBoundingClientRect(); return own.top < bar.bottom || own.bottom > menu.top || own.right > board.left; }).map(key => key.dataset.key)
                    .concat(side.scrollHeight > side.clientHeight + 1 ? ['it scrolls'] : []);
            }
            """);
        Assert.Empty(hidden);
        await Expect(_page.Locator(".wk-side .key")).ToHaveCountAsync(mix == "" ? 36 : 34);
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
                    const at = part => document.querySelector(part).getBoundingClientRect(), [title, side, boards] = ['h1', '.wk-side', '.wk-boards'].map(at);
                    const seen = ['.wk-bar', '.wk-side'].filter(part => document.querySelector(part).checkVisibility()).join(' and ');
                    return `${seen}${document.documentElement.scrollWidth > innerWidth ? ', scrolls sideways' : ''}${title.bottom < Math.min(side.top || Infinity, boards.top) ? ', title over all' : ''}`;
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
        await Expect(boards).ToHaveCountAsync(36);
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
    [MemberData(nameof(Languages))]
    public async Task NothingIsCutInTheListOfAllChartsOnANarrowPhone(string language, Engine engine)
    {
        await OpenAsync(engine, 360, 740, $"?language={language}");
        await OpenTheListAsync();

        Assert.Empty(await _page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('#wk-all :is(.piu-h2, .piu-eyebrow, .side, .side > .many, .level, .key small, .key .facts)')]
                .filter(part => part.scrollWidth > part.clientWidth + 1 && getComputedStyle(part).display !== 'inline').map(part => `${part.textContent}: ${part.scrollWidth} in ${part.clientWidth}`)
            """));
        Assert.Equal(360, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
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
        await _page.GotoAsync(Week + query);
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
