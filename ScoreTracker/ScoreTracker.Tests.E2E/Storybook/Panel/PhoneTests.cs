using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class PhoneTests(StorybookFixture storybook) : PanelTestBase(storybook)
{
    private const int Phone = 390;
    private const int AboveAKeyboard = 464;

    private const string WhereYouWere = """
        localStorage.setItem('recent-pages:11111111-1111-1111-1111-111111111111', JSON.stringify({
            pages: ['pumbility', 'community:united states of america', 'weekly-charts', 'titles', 'my-sessions', 'rivals'],
            folders: ['d22', 's22', 'd23', 's20', 'd24', 's23', 'd20']
        }))
        """;

    private ILocator Slots => Page.Locator("[data-panel=slots]");

    private ILocator Slot(string name) => Slots.GetByText(name, new LocatorGetByTextOptions { Exact = true });

    private ILocator Scroller => Panel.Locator("[data-panel=scroll]");

    private ILocator MenuOfPages => Panel.Locator("[data-panel=pages]");

    private async Task OpenPhoneAsync(Engine engine = Engine.Chrome, int width = Phone, string address = Here)
    {
        await OpenAsync(address, engine, width);
        await Page.EvaluateAsync(WhereYouWere);
    }

    private async Task OpenSheetAsync()
    {
        await Menu.TapAsync();
        await ExpectOpenAsync();
        await Expect(Panel.Locator(".sh-wait")).ToHaveCountAsync(0);
        await Expect(Rows.First).ToBeVisibleAsync();
    }

    private Task ShowKeyboardAsync(int? visible, int from = 0, double scale = 1)
    {
        return Page.EvaluateAsync("""
            ([height, offsetTop, scale]) => {
                const is = value => ({ get: () => value, configurable: true });
                Object.defineProperties(visualViewport, { height: is(height), offsetTop: is(offsetTop), scale: is(scale) });
                visualViewport.dispatchEvent(new Event('resize'));
            }
            """, new[] { visible ?? 800, from, scale });
    }

    private async Task FlickAsync(Engine engine)
    {
        if (engine == Engine.Safari)
        {
            await Scroller.EvaluateAsync("""
                scroller => {
                    scroller.dispatchEvent(new PointerEvent('pointerdown', { pointerType: 'touch', bubbles: true }));
                    scroller.scrollTop = 300;
                }
                """);
            return;
        }

        var devTools = await Page.Context.NewCDPSessionAsync(Page);
        await TouchAsync("touchStart", 420);
        for (var y = 400; y >= 200; y -= 20) await TouchAsync("touchMove", y);
        await FramesAsync(10);
        await TouchAsync("touchMove", 200);
        await TouchAsync("touchEnd");

        Task TouchAsync(string type, params int[] at)
        {
            return devTools.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
            {
                ["type"] = type, ["touchPoints"] = at.Select(y => new Dictionary<string, object> { ["x"] = 195, ["y"] = y }).ToArray()
            });
        }
    }

    private Task<int> ScrolledAsync()
    {
        return Page.EvaluateAsync<int>("Math.round(scrollY)");
    }

    private async Task<LocatorBoundingBoxResult> BoxOfAsync(ILocator what)
    {
        await Page.EvaluateAsync("Promise.all([...document.querySelectorAll('[data-panel=sheet], [data-panel=slots]')].flatMap(each => each.getAnimations()).map(moving => moving.finished))").WaitAsync(StorybookFixture.LongerThanItEverTakes);
        return (await what.BoundingBoxAsync())!;
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-029")]
    [Trait("Verifies", "NAV-025")]
    public async Task OneTapOnMenuHasTheCursorInTheBoxBeforeTheTapIsOver(Engine engine)
    {
        await OpenAsync(engine: engine, width: Phone);
        await Expect(Box).ToBeAttachedAsync();
        Assert.True(await Page.EvaluateAsync<bool>("document.activeElement === document.body"));
        await Page.EvaluateAsync("""
            () => {
                window.addEventListener('click', () => { window.isInTheTap = true; }, true);
                window.addEventListener('click', () => { window.isInTheTap = false; });
                document.querySelector('[data-panel=sheet] input').addEventListener('focus', () => { window.hadTheCursorInTheTap = window.isInTheTap; });
            }
            """);

        await Menu.TapAsync();

        Assert.True(await Page.EvaluateAsync<bool>("window.hadTheCursorInTheTap === true && document.activeElement === document.querySelector('[data-panel=sheet] input')"));
        await ExpectOpenAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-029")]
    [Trait("Verifies", "RECENT-001")]
    [Trait("Verifies", "RECENT-002")]
    public async Task FourPagesAndSixFoldersStandAboveTheKeyboard(Engine engine)
    {
        await OpenPhoneAsync(engine);
        await OpenSheetAsync();
        await ShowKeyboardAsync(AboveAKeyboard);

        var sheet = await BoxOfAsync(Panel);
        AssertSamePlaces([0, AboveAKeyboard], [sheet.Y, sheet.Y + sheet.Height]);
        Assert.Equal(["PUMBILITY", "United States of America", "Weekly Charts", "Titles"], await WordsOf(RecentPages));
        Assert.Equal(["D22", "S22", "D23", "S20", "D24", "S23"], await BallsAsync(RecentFolders));
        var folders = await BoxOfAsync(RecentFolders);
        Assert.InRange(folders.Y + folders.Height, 0, AboveAKeyboard);
        var tops = await RecentFolders.Locator(".sh-ball").EvaluateAllAsync<double[]>("balls => balls.map(ball => ball.getBoundingClientRect().top)");
        AssertSamePlaces(tops.Select(_ => tops[0]).ToArray(), tops);

        await ShowKeyboardAsync(AboveAKeyboard, 60);
        AssertSamePlaces([60], [(await BoxOfAsync(Panel)).Y]);
        await ShowKeyboardAsync(400, 100, 2);
        AssertSamePlaces([0], [(await BoxOfAsync(Panel)).Y]);
        await ShowKeyboardAsync(null);
        sheet = await BoxOfAsync(Panel);
        AssertSamePlaces([(await BoxOfAsync(Slots)).Y], [sheet.Y + sheet.Height]);

        await ShowKeyboardAsync(AboveAKeyboard, 120);
        var link = MenuOfPages.Locator("[data-entry=titles]");
        await link.ScrollIntoViewIfNeededAsync();
        await link.TapAsync();
        await ExpectAddressAsync("/Titles");
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-013")]
    public async Task TheNoteThatImportingNeedsAConnectionMovesNoRow()
    {
        await OpenPhoneAsync(width: 360, address: $"{Here}&language=ko-KR");
        await OpenSheetAsync();
        var note = Panel.Locator("[data-panel=import-offline]");
        await Expect(note).ToBeVisibleAsync();
        var withTheNote = (await BoxOfAsync(Rows.First)).Y;

        await note.EvaluateAsync("note => { note.style.display = 'none'; }");

        AssertSamePlaces([(await BoxOfAsync(Rows.First)).Y], [withTheNote]);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "NAV-029")]
    public async Task AFlickPutsTheKeyboardAwayAndAPressInTheBoxBringsItBack(Engine engine)
    {
        await OpenPhoneAsync(engine);
        await OpenSheetAsync();
        await ShowKeyboardAsync(AboveAKeyboard);

        await FlickAsync(engine);
        await Expect(Box).Not.ToBeFocusedAsync();
        await Expect(Panel).ToBeVisibleAsync();
        await Expect(Panel).Not.ToHaveAttributeAsync("data-above-keyboard", "");

        await Box.TapAsync();
        await Expect(Box).ToBeFocusedAsync();
        await Expect(Panel).ToHaveAttributeAsync("data-above-keyboard", "");
        await Box.PressSequentiallyAsync("d");
        Assert.Equal(0, await Scroller.EvaluateAsync<int>("scroller => scroller.scrollTop"));
        await Expect(Panel.Locator("[data-panel=found] .sh-wait")).ToHaveCountAsync(0);
        await FlickAsync(engine);
        await Expect(Box).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-025")]
    [Trait("Verifies", "NAV-029")]
    public async Task EveryWayOutLeavesYouWhereYouWereOnThePage(Engine engine)
    {
        await OpenAsync("/Titles", engine, Phone);
        await Page.GotoAsync(Here);
        var waysOut = new (string Name, Func<Task> Go)[]
        {
            ("the phone's Back", () => Page.EvaluateAsync("history.back()")), ("Escape", () => Page.Keyboard.PressAsync("Escape")), ("Menu", () => Menu.TapAsync()), ("the arrow", () => Back.TapAsync())
        };

        foreach (var (name, go) in waysOut)
        {
            await Page.EvaluateAsync("scrollTo(0, 0)");
            await Page.EvaluateAsync("scrollTo(0, 500)");
            await Page.EvaluateAsync("shell.openSearch()");
            await ExpectOpenAsync();
            await Page.Keyboard.TypeAsync(name == "Escape" ? "" : "d22");

            await go();
            await ExpectClosedAsync();
            await FramesAsync(10);

            Assert.Equal($"{name}: 500", $"{name}: {await ScrolledAsync()}");
            await ExpectAddressAsync(Here);
        }

        Assert.Equal(0, await Page.EvaluateAsync<int>("stepsHeard"));
        await Page.EvaluateAsync("history.back()");
        await ExpectAddressAsync("/Titles");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-029")]
    public async Task AnAddressThePageWritesUnderTheSheetStays(Engine engine)
    {
        await OpenAsync("/TierLists", engine, Phone);
        await Menu.TapAsync();
        await ExpectOpenAsync();
        await Page.EvaluateAsync("history.replaceState(null, '', '/TierLists/Double/18?TierListType=Pass')");
        await ExpectOpenAsync();

        await Page.EvaluateAsync("history.back()");
        await ExpectClosedAsync();

        await ExpectAddressAsync("/TierLists/Double/18?TierListType=Pass");
        Assert.Equal(0, await Page.EvaluateAsync<int>("stepsHeard"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-029")]
    public async Task ThePageBehindDoesNotScroll(Engine engine)
    {
        await OpenPhoneAsync(engine);
        await Page.EvaluateAsync("scrollTo(0, 300)");
        await Page.Keyboard.PressAsync("/");
        await ExpectOpenAsync();

        foreach (var (x, y) in new[] { (200, 30), (200, 400), (200, 780) })
        {
            await Page.Mouse.MoveAsync(x, y);
            for (var turn = 0; turn < 4; turn++) await Page.Mouse.WheelAsync(0, 900);
            await FramesAsync(10);
            Assert.Equal(300, await ScrolledAsync());
        }

        await Expect(MenuOfPages.Locator("[data-entry=about]")).ToBeInViewportAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "SEARCH-025")]
    [Trait("Verifies", "PAGE-003")]
    public async Task GoOpensTheAnswerAndTheMenuStepsAsideForIt(Engine engine)
    {
        await OpenPhoneAsync(engine);
        await OpenSheetAsync();
        await Expect(Box).ToHaveAttributeAsync("enterkeyhint", "go");
        await Expect(Marked).ToHaveCountAsync(1);

        await TypeAsync("d22");
        await Expect(MenuOfPages).ToBeHiddenAsync();
        await Panel.Locator("[data-panel=box] [data-panel=empty]").TapAsync();
        await Expect(MenuOfPages).ToBeVisibleAsync();
        await TypeAsync("d22");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
    }

    [Fact]
    [Trait("Verifies", "NAV-029")]
    [Trait("Verifies", "SEARCH-013")]
    [Trait("Verifies", "SEARCH-019")]
    public async Task TurningThePhoneKeepsTheSheetAndWhatIsTyped()
    {
        await OpenPhoneAsync();
        await OpenSheetAsync();
        await Page.SetViewportSizeAsync(844, 390);
        await Expect(RecentPages).ToHaveCountAsync(5);
        await Expect(Box).ToBeFocusedAsync();

        await TypeAsync("gargoyle");
        await Expect(Marked.Locator(".sh-ball")).ToHaveCountAsync(8);
        await Page.SetViewportSizeAsync(Phone, 844);
        await Expect(Box).ToHaveValueAsync("gargoyle");
        Assert.Equal(["Gargoyle", "Gargoyle - FULL SONG -"], await WordsOf(Rows));
        await Expect(Marked.Locator(".sh-ball")).ToHaveCountAsync(3);
        await Expect(Marked.Locator("[data-part=more]")).ToHaveTextAsync("+5");

        await Page.SetViewportSizeAsync(1024, 768);
        await Expect(Panel).ToBeHiddenAsync();
        await Expect(Page.Locator("[data-panel=panel]")).ToBeVisibleAsync();
        await Expect(Page.Locator("[data-panel=bar] [data-panel=box] input")).ToHaveValueAsync("gargoyle");
        await Page.SetViewportSizeAsync(768, 1024);
        await Expect(Panel).ToBeVisibleAsync();
        await Expect(Box).ToHaveValueAsync("gargoyle");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "NAV-012")]
    [Trait("Verifies", "NAV-027")]
    [Trait("Verifies", "NAV-028")]
    public async Task TheSlotOfThePageIsMarkedAlsoWhenOnlyTheAddressChanges(Engine engine)
    {
        await OpenAsync(engine: engine, width: Phone);
        var marked = Slots.Locator("[aria-current=page]");
        await Expect(marked).ToHaveTextAsync("Tiers");

        await Menu.TapAsync();

        await Page.EvaluateAsync("history.pushState(null, '', '/weeklycharts/2026')");
        await Expect(marked).ToHaveTextAsync("Weekly");
        await Page.EvaluateAsync("history.replaceState(null, '', '/PumbilityCalculator')");
        await Expect(marked).ToHaveCountAsync(0);

        await Slot("PUMBILITY").TapAsync();
        await ExpectAddressAsync("/Pumbility");
        await Expect(marked).ToHaveTextAsync("PUMBILITY");
        await Expect(Panel).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData("", "Charts")]
    [InlineData("&onemix", null)]
    [Trait("Verifies", "NAV-012")]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task ChartsIsMarkedOnTheListsBesideItForWhoSeesThem(string visitor, string? slot)
    {
        await OpenAsync($"/WeeklyCharts?who=visitor{visitor}", width: Phone);
        var marked = Slots.Locator("[aria-current=page]");
        await Expect(marked).ToHaveTextAsync("Weekly");

        foreach (var address in new[] { "/songs", "/Artists/banya", "/StepArtists", "/Mixes/phoenix-2/1.03.0" })
        {
            await Page.EvaluateAsync("address => { history.pushState(null, '', '/About'); history.pushState(null, '', address); }", address);
            if (slot == null) await Expect(marked).ToHaveCountAsync(0);
            else await Expect(marked).ToHaveTextAsync(slot);
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "NAV-028")]
    [Trait("Verifies", "NAV-029")]
    public async Task ASlotIsPressedToTheEndThoughWithoutTheSheetTheSlotsAreAway(Engine engine)
    {
        await OpenAsync(engine: engine, width: Phone);
        await Page.EvaluateAsync("scrollTo(0, 400)");
        await Expect(Slots).Not.ToBeInViewportAsync();

        await OpenWithTheKeyAndPressAsync(Menu);
        await ExpectClosedAsync();
        await Expect(Slots).Not.ToBeInViewportAsync();

        await OpenWithTheKeyAndPressAsync(Slot("Weekly"));
        await ExpectAddressAsync("/WeeklyCharts");

        async Task OpenWithTheKeyAndPressAsync(ILocator slot)
        {
            await Page.Keyboard.PressAsync("/");
            await ExpectOpenAsync();
            var at = await BoxOfAsync(slot);
            await Page.Mouse.MoveAsync(at.X + at.Width / 2, at.Y + at.Height / 2);
            await Page.Mouse.DownAsync();
            await FramesAsync(10);
            await Page.Mouse.UpAsync();
        }
    }

    [Fact]
    [Trait("Verifies", "NAV-016")]
    public async Task ThePagesOwnBarStandsOnTheSlotsAndTheyComeBackForTheSheet()
    {
        await OpenAsync(width: Phone);
        await Page.EvaluateAsync("""
            () => {
                document.body.insertAdjacentHTML('beforeend', '<div class="page-dock" style="height:3.5rem">Filters</div>');
                shell.setDockState(true, false);
            }
            """);
        var dock = Page.Locator(".page-dock");
        AssertSamePlaces([(await BoxOfAsync(Slots)).Y], [(await BoxOfAsync(dock)).Y + (await BoxOfAsync(dock)).Height]);

        await Page.EvaluateAsync("scrollTo(0, 400)");
        await Expect(Slots).Not.ToBeInViewportAsync();
        await Page.Keyboard.PressAsync("/");
        await ExpectOpenAsync();
        await Expect(Slots).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        await Page.Keyboard.PressAsync("Escape");

        await Page.EvaluateAsync("shell.setDockState(false, true)");
        await Expect(Slots).ToBeHiddenAsync();
        await Expect(Page.Locator("[data-panel=bar]")).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "NAV-016")]
    public async Task TheSlotsGoByHowFarYouScrolledNotHowFastAndAreBackAtTheEnd(Engine engine)
    {
        await OpenAsync(engine: engine, width: Phone);
        await Page.EvaluateAsync("document.body.insertAdjacentHTML('beforeend', '<div style=\"height:200rem\"></div>')");

        await ScrollAsync(0, 8);
        await Expect(Slots).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        await ScrollAsync(8, 40);
        await Expect(Slots).Not.ToBeInViewportAsync();
        await ScrollAsync(40, 34);
        await Expect(Slots).Not.ToBeInViewportAsync();
        await ScrollAsync(34, 26);
        await Expect(Slots).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });

        await ScrollAsync(26, 60);
        await Expect(Slots).Not.ToBeInViewportAsync();
        await Page.EvaluateAsync("scrollTo(0, document.documentElement.scrollHeight)");
        await Expect(Slots).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
    }

    private Task ScrollAsync(int from, int to) => Page.EvaluateAsync("""
        async ([from, to]) => {
            const aFrame = () => new Promise(requestAnimationFrame), by = Math.sign(to - from) * 2;
            for (let y = from; y !== to; y += by) { scrollTo(0, y + by); await aFrame(); await aFrame(); }
        }
        """, new[] { from, to });

    [Fact]
    [Trait("Verifies", "NAV-028")]
    public async Task TheSlotsAndTheSheetKeepClearOfThePhonesHomeBar()
    {
        const int homeBar = 34;
        await OpenAsync(width: Phone);
        var devTools = await Page.Context.NewCDPSessionAsync(Page);
        await devTools.SendAsync("Emulation.setSafeAreaInsetsOverride",
            new Dictionary<string, object> { ["insets"] = new Dictionary<string, object> { ["bottom"] = homeBar } });

        await Menu.TapAsync();
        await ExpectOpenAsync();

        var words = await BoxOfAsync(Menu.Locator("span"));
        Assert.InRange(words.Y + words.Height, 0, 800 - homeBar);
        var sheet = await BoxOfAsync(Panel);
        AssertSamePlaces([(await BoxOfAsync(Slots)).Y], [sheet.Y + sheet.Height]);
    }
}
