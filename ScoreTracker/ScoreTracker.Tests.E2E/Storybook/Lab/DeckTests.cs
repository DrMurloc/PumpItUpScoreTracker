using Microsoft.Playwright;
using ScoreTracker.Storybook;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DeckTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Reel = "#reel .rail";

    private const string WhatTheMiddleHolds = """
        rail => {
          const box = rail.getBoundingClientRect(), middle = box.left + box.width / 2, far = key => { const at = key.getBoundingClientRect(); return Math.abs(at.left + at.width / 2 - middle); };
          const key = [...rail.children].reduce((a, b) => far(b) < far(a) ? b : a); return `${key.dataset.key} ${far(key) < 1 ? 'in the middle' : `${far(key).toFixed(1)} beside it`}, ${rail.querySelector('[aria-selected=true]').dataset.key} open`;
        }
        """;

    private const string NotesWhatOpens = """
        document.addEventListener('DOMContentLoaded', () => {
          window.opened = []; window.rolled = 0; document.addEventListener('scroll', e => { if (e.target.matches?.('.rail')) window.rolled++; }, true);
          window.pressed = 0; document.addEventListener('click', () => window.pressed++);
          new MutationObserver(all => { for (const { target } of all) if (target.closest('#reel') && target.getAttribute('aria-selected') === 'true') window.opened.push(target.dataset.key); })
            .observe(document, { subtree: true, attributes: true, attributeFilter: ['aria-selected'] });
        });
        """;

    private const string CountsWhenThePageMovesIt = """
        rail => {
          const { get, set } = Object.getOwnPropertyDescriptor(Element.prototype, 'scrollLeft'); window.movedByThePage = 0;
          Object.defineProperty(rail, 'scrollLeft', { get, set(x) { window.movedByThePage++; set.call(this, x); } });
        }
        """;

    private ILocator Rail => Page.Locator(Reel);

    private ILocator Heard => Page.Locator("#heard");

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMouseThatDragsTheReelOpensEachChartInTheMiddleAndItSettlesOnOne(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);
        var box = (await Rail.BoundingBoxAsync())!;
        var (x, y) = (box.X + 300, box.Y + box.Height / 2);

        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x - 200, y, new MouseMoveOptions { Steps = 20 });
        await ExpectOpenInTheReelAsync("d20", resting: false);
        await StopHereAsync(x - 200, y);
        await Page.Mouse.UpAsync();

        await ExpectOpenInTheReelAsync("d20");
        Assert.Equal(["d21", "s20", "d20"], await OpenedAsync());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMouseThatLetGoBesideTheReelDoesNotDragItWhenItComesBack(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);
        var (x, y) = await MiddleOfAsync(Rail);

        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x, y - 200, new MouseMoveOptions { Steps = 10 });
        await Page.Mouse.UpAsync();
        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.MoveAsync(x - 150, y, new MouseMoveOptions { Steps = 10 });
        await FramesAsync(5);

        await ExpectOpenInTheReelAsync("s21");
        Assert.Empty(await OpenedAsync());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AReelWhosePositionIsMovedOpensEachChartInTheMiddleAndComesToRestOnOne(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);

        await Rail.EvaluateAsync("async rail => { for (let i = 0; i < 6; i++) { rail.scrollLeft += 60; await new Promise(requestAnimationFrame); await new Promise(requestAnimationFrame); } }");

        await ExpectOpenInTheReelAsync("s18");
        Assert.Equal(["d21", "s20", "d20", "s19", "d19", "s18"], await OpenedAsync());
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.rolled"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-027")]
    public async Task AFingerThatFlicksTheReelLetsItRollAndItComesToRestOnAChart()
    {
        await OpenAsync("Decks", Engine.Chrome, true, NotesAsync, wholeChrome: true);
        var box = (await Rail.BoundingBoxAsync())!;
        await Rail.EvaluateAsync(CountsWhenThePageMovesIt);

        const int pull = 170;
        var from = await Rail.EvaluateAsync<double>("rail => rail.scrollLeft");

        await FlickAsync(box.X + 320, box.Y + box.Height / 2, -pull, 100);

        await ExpectTheReelStaysOnAWholeJacketAsync();
        Assert.True(await Rail.EvaluateAsync<double>("rail => rail.scrollLeft") - from > pull);
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.movedByThePage"));
        var opened = (await OpenedAsync()).Select(id => Array.IndexOf(Order, id)).ToArray();
        Assert.Equal(opened.Distinct().Order(), opened);
        Assert.InRange(opened[^1], Array.IndexOf(Order, "d20"), Order.Length - 1);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressOnAJacketBringsItToTheMiddle(Engine engine)
    {
        await OpenAsync("Decks", engine, true);
        await ExpectOpenInTheReelAsync("s21");

        await Key("s20").ClickAsync();
        await ExpectOpenInTheReelAsync("s20");
        await Key("s22").ClickAsync();

        await ExpectOpenInTheReelAsync("s22");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThePageHearsOnceWhereItCameToRestAndCanOpenAChartItself(Engine engine)
    {
        await OpenAsync("LiveDecks", engine, true);
        await Key("s21").FocusAsync();
        await Page.EvaluateAsync("() => { for (let i = 0; i < 3; i++) document.activeElement.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight', bubbles: true, cancelable: true })); }");
        await Expect(Heard).ToHaveTextAsync("d20");
        await ExpectOpenInTheReelAsync("d20");

        await PressAsync("elsewhere");

        await ExpectOpenInTheReelAsync("d16");
        await Expect(Heard).ToHaveTextAsync("d20");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AChartThatIsSwitchedOffIsASpineThatTheReelAndTheKeysPassByAndAPressOpens(Engine engine)
    {
        await OpenAsync("Decks?of=rivals", engine, true);
        Assert.Equal(12, (await Key("s20").BoundingBoxAsync())!.Width);

        await Key("d21").ClickAsync();
        await ExpectOpenInTheReelAsync("d21");
        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectOpenInTheReelAsync("s19");
        await Key("d20").ClickAsync();
        await ExpectOpenInTheReelAsync("d20");
        await Page.Keyboard.PressAsync("ArrowLeft");

        await ExpectOpenInTheReelAsync("d21");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ChartsThatAreSwitchedOffInPlaceOpenOnlyTheOneThePageNamesAndCountAsNoHand(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);
        await Key("d17").ClickAsync();
        await ExpectOpenInTheReelAsync("d17");

        await Page.EvaluateAsync("""
            () => {
              window.opened = []; window.heard = []; document.addEventListener('chartopened', e => window.heard.push(e.detail.open));
              for (const part of document.querySelectorAll('[data-deck] [data-is]')) if (!['s21', 's19'].includes(part.dataset.key)) part.dataset.is = 'off';
              for (const deck of document.querySelectorAll('[data-deck]')) deck.dataset.open = 's19';
            }
            """);

        await ExpectOpenInTheReelAsync("s19");
        await Page.WaitForFunctionAsync("() => { const at = document.querySelector('#reel .rail').scrollLeft; if (at !== window.stoodAt) Object.assign(window, { stoodAt: at, since: performance.now() }); return performance.now() - since > 700; }");
        await ExpectOpenInTheReelAsync("s19");
        Assert.Equal(["s19"], await OpenedAsync());
        Assert.Empty(await Page.EvaluateAsync<string[]>("window.heard"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-027")]
    [Trait("Verifies", "GAMELIB-019")]
    public async Task AFingerPullsTheReelToAChartThatStandsAloneBetweenSwitchedOffOnesAndItStaysThere()
    {
        await OpenAsync("Decks?of=rivals", Engine.Chrome, true, NotesAsync, wholeChrome: true);
        var (x, y) = await MiddleOfAsync(Rail);

        await FlickAsync(x, y, 90, 300);

        await ExpectTheReelStaysOnAWholeJacketAsync();
        Assert.Equal(["d23"], await OpenedAsync());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [Trait("Verifies", "GAMELIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AWheelTurnsTheReelToAChartThatStandsAloneBetweenSwitchedOffOnesAndItStaysThere(Engine engine)
    {
        await OpenAsync("Decks?of=rivals", engine, before: NotesAsync);
        await Page.SetViewportSizeAsync(390, 800);
        await ExpectOpenInTheReelAsync("s21");
        var (x, y) = await MiddleOfAsync(Rail);

        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.WheelAsync(-100, 0);

        await Page.WaitForFunctionAsync("() => window.opened.length > 0");
        await ExpectTheReelStaysOnAWholeJacketAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AReelWithoutAChartTakesAPullAndNothingBreaks(Engine engine)
    {
        await OpenAsync("Decks", engine, true);
        await ExpectOpenInTheReelAsync("s21");
        await Rail.EvaluateAsync("async rail => { rail.replaceChildren(); await new Promise(requestAnimationFrame); }");
        var (x, y) = await MiddleOfAsync(Rail);

        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x - 100, y, new MouseMoveOptions { Steps = 5 });
        await Page.Mouse.UpAsync();
        await FramesAsync(2);

        await Expect(Page.Locator("[data-pos=now]")).ToHaveAttributeAsync("data-key", "s21");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASwipeByPointerEventsAndTheBarsPassByWhatIsSwitchedOff(Engine engine)
    {
        await OpenAsync("Decks?of=rivals", engine, true, NotesAsync);

        await PullTheBoardByScriptAsync(-200, 20);
        await ExpectOpenAsync("d21");
        await PullTheBoardByScriptAsync(-200, 20);
        await ExpectOpenAsync("s19");
        await RunAlongTheBarsByScriptAsync("s19", "d16");

        await ExpectOpenAsync("d16");
        Assert.Equal(["d21", "s19", "d18", "s17", "d16"], await OpenedAsync());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheOpenJacketIsWholeAndSaysInWordsWhatTheOthersSayInNumbers(Engine engine)
    {
        await OpenAsync("Decks", engine, true);
        await ExpectOpenInTheReelAsync("s21");
        const string look = "key => { const at = key.querySelector('.pic').getBoundingClientRect(), said = [...key.querySelectorAll('.word')].filter(word => word.offsetWidth > 1).map(word => word.textContent.trim()); return `${Math.round(at.width)} by ${Math.round(at.height)}, ${said.join(' and ') || 'no words'}`; }";

        Assert.Equal("100 by 56, You and players", await Key("s21").EvaluateAsync<string>(look));
        Assert.Equal("56 by 56, no words", await Key("d21").EvaluateAsync<string>(look));
        await Key("d21").ClickAsync();
        await ExpectOpenInTheReelAsync("d21");

        Assert.Equal("56 by 56, no words", await Key("s21").EvaluateAsync<string>(look));
        Assert.Equal("100 by 56, You and players", await Key("d21").EvaluateAsync<string>(look));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AThumbDrawnAlongTheBarsByPointerEventsOpensEveryChartItPassesAndPressesNothing(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);

        await RunAlongTheBarsByScriptAsync("d27", "d18");

        await ExpectOpenAsync("d18");
        Assert.Equal(Order.TakeWhile(id => id != "s18").Append("s18").Append("d18"), await OpenedAsync());
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.pressed"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-027")]
    public async Task AFingerDrawnAlongTheBarsStaysWhereItLiftsAndPressesNothing()
    {
        await OpenAsync("Decks", Engine.Chrome, true, NotesAsync);
        var (from, to) = (await MiddleOfAsync(Bar("d27")), await MiddleOfAsync(Bar("d18")));

        await FlickAsync(from.X, from.Y, to.X - from.X, 900);

        await ExpectOpenAsync("d18");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.pressed"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABoardPulledByPointerEventsGoesOnWhenItIsFarOrFlickedAndGoesBackWhenNot(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);

        await PullTheBoardByScriptAsync(-60, 60);
        await ExpectOpenAsync("s21");
        await PullTheBoardByScriptAsync(-130, 60);
        await ExpectOpenAsync("d21");
        await PullTheBoardByScriptAsync(-60, 8);
        await ExpectOpenAsync("s20");
        await PullTheBoardByScriptAsync(130, 60);

        await ExpectOpenAsync("d21");
        await ExpectOpenInTheReelAsync("d21");
        Assert.Equal(["d21", "s20", "d21"], await OpenedAsync());
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.pressed"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-027")]
    public async Task AFingerPullsTheNextBoardAlongAndOneThatGoesDownScrollsThePage()
    {
        await OpenAsync("Decks", Engine.Chrome, true, NotesAsync, wholeChrome: true);
        var button = await MiddleOfAsync(Page.Locator("[data-pos=now]").GetByRole(AriaRole.Button));

        await FlickAsync(button.X, button.Y, -150, 500);
        await ExpectOpenAsync("d21");
        await FlickAsync(200, 700, 0, 300, down: -400);
        await Page.WaitForFunctionAsync("scrollY > 200");
        await ExpectOpenAsync("d21");
        await FlickAsync(300, 400, -200, 500);

        await ExpectOpenAsync("s20");
        await Page.WaitForFunctionAsync("() => Math.abs(document.querySelector('.piu-swipeboards').getBoundingClientRect().top - 56) < 1");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.pressed"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhileABoardIsPulledTheReelGoesWithItAndPastTheLastChartItOnlyGives(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);
        const string at = "() => [new DOMMatrix().translateSelf(parseFloat(getComputedStyle(document.querySelector('.piu-swipeboards > .table')).translate) || 0).e, document.querySelector('#reel .rail').scrollLeft]";
        var rested = (await Page.EvaluateAsync<double[]>(at))[1];

        await PullTheBoardByScriptAsync(-172, 60, lifts: false);
        var half = await Page.EvaluateAsync<double[]>(at);
        Assert.Equal(-163, half[0], 1d);
        Assert.InRange(half[1] - rested, 25, 35);
        await PullTheBoardByScriptAsync(0, 1, begins: false);
        await ExpectOpenAsync("d21");

        await Page.EvaluateAsync("document.querySelector('.piu-swipeboards').dataset.open = 'daily'");
        await ExpectOpenInTheReelAsync("daily");
        await PullTheBoardByScriptAsync(-209, 60, lifts: false);
        Assert.Equal(-44, (await Page.EvaluateAsync<double[]>(at))[0], 1d);
        await PullTheBoardByScriptAsync(0, 1, begins: false);
        await Page.WaitForFunctionAsync($"() => ({at})()[0] === 0");
        await ExpectOpenAsync("daily");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-028")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task UnfoldedAndFoldedTheSameChartIsOpenAndNothingLoads(Engine engine)
    {
        await OpenAsync("Decks", engine, true);
        await Key("s20").ClickAsync();
        await ExpectOpenInTheReelAsync("s20");
        await Expect(Lines).ToBeHiddenAsync();
        await Page.WaitForFunctionAsync("() => [...document.querySelectorAll('#reel img')].every(picture => picture.complete)");
        var loaded = await LoadedAsync();

        await Page.SetViewportSizeAsync(750, 740);
        await Expect(Lines).ToBeVisibleAsync();
        await Expect(Rail).ToBeHiddenAsync();
        await Expect(Page.Locator("#line")).ToHaveCSSAsync("height", "0px");
        await ExpectTheFrameAroundAsync("s20");
        await ExpectOpenAsync("s20");
        await Line("s19").ClickAsync();
        await ExpectTheFrameAroundAsync("s19");

        await Page.SetViewportSizeAsync(390, 800);
        await Expect(Lines).ToBeHiddenAsync();
        await ExpectOpenInTheReelAsync("s19");
        await ExpectOpenAsync("s19");
        Assert.Empty((await LoadedAsync()).Except(loaded));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowKeysGoToTheNextChartAndInTheLadderToTheNextLevelOnItsSide(Engine engine)
    {
        await OpenAsync("Decks", engine);
        await Line("s21").FocusAsync();

        foreach (var (press, opens) in new[] { ("ArrowDown", "s20"), ("ArrowRight", "d20"), ("ArrowUp", "d21"), ("ArrowLeft", "s21") })
        {
            await Page.Keyboard.PressAsync(press);
            await ExpectOpenAsync(opens);
            await Expect(Line(opens)).ToBeFocusedAsync();
            await ExpectTheFrameAroundAsync(opens);
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithNothingInFocusTheArrowKeysAreTheDecksAndOnABoardTheFocusGoesAlong(Engine engine)
    {
        await OpenAsync("Decks", engine);
        await Page.EvaluateAsync("document.activeElement.blur()");
        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectOpenAsync("d21");

        await Page.Locator("[data-pos=now]").GetByRole(AriaRole.Button).FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectOpenAsync("s20");
        await Expect(Page.Locator("#week-s20")).ToBeFocusedAsync();
        await Expect(Page.Locator(".piu-swipeboards > [role=status]")).ToHaveTextAsync("8 6, Single 20, 7 players, somebody from your communities is on it, Your best would be #4");

        await Box("elsewhere").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectOpenAsync("s20");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhoeverWantsLessMotionSeesNothingGlide(Engine engine)
    {
        await OpenAsync("Decks", engine, true, page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

        var seen = await Page.EvaluateAsync<string>($"() => {{ document.querySelector('{Reel} > [data-key=d18]').click(); return `${{({WhatTheMiddleHolds})(document.querySelector('{Reel}'))}}, ${{document.getAnimations().length}} moving`; }}");
        Assert.Equal("d18 in the middle, d18 open, 0 moving", seen);

        await Page.SetViewportSizeAsync(1280, 800);
        await ExpectTheFrameAroundAsync("d18");
        await Line("s18").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowUp");
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnlyTheOpenBoardCanBeReachedAndTheLadderOpensWithoutAPressAfterAMouseRanAlongIt(Engine engine)
    {
        await OpenAsync("Decks", engine, before: NotesAsync);
        var (from, to) = (await MiddleOfAsync(Line("s21")), await MiddleOfAsync(Line("s18")));

        await Page.Mouse.MoveAsync(from.X, from.Y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(to.X, to.Y, new MouseMoveOptions { Steps = 12 });
        await Page.Mouse.UpAsync();

        await ExpectOpenAsync("s18");
        await ExpectTheFrameAroundAsync("s18");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.pressed"));
        await Expect(Page.Locator(".lies:not([inert])")).ToHaveCountAsync(1);
        await Expect(Page.Locator("[data-pos=now]:not([inert])")).ToHaveCountAsync(1);
        await Expect(Line("s18")).ToHaveAttributeAsync("aria-controls", "week-s18");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALiveDeckThatIsDrawnAgainKeepsWhatIsOpen(Engine engine)
    {
        await OpenAsync("LiveDecks", engine, true);
        await PullTheBoardByScriptAsync(-200, 20);
        await ExpectOpenAsync("d21");
        await Expect(Heard).ToHaveTextAsync("d21");
        await PullTheBoardByScriptAsync(-200, 20);
        await Expect(Heard).ToHaveTextAsync("d21 s20");

        await PressAsync("elsewhere");
        await ExpectOpenAsync("d16");
        await ExpectOpenInTheReelAsync("d16");
        var ticks = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("than => +document.querySelector('#ticks').textContent > than + 1", ticks);

        await ExpectOpenAsync("d16");
    }

    private static readonly string[] Order = SampleWeek.Keys.Select(key => key.Id).ToArray();

    private ILocator Lines => Page.Locator("#ladder .lines");

    private ILocator Line(string id) => Lines.Locator($"[data-key={id}]");

    private ILocator Bar(string id) => Page.Locator($"#line [data-key={id}]");

    private ILocator Key(string id) => Page.Locator($"{Reel} > [data-key={id}]");

    private static Task NotesAsync(IPage page) => page.AddInitScriptAsync(NotesWhatOpens);

    private Task<string[]> LoadedAsync() => Page.EvaluateAsync<string[]>("performance.getEntriesByType('resource').map(each => each.name)");

    private Task<string[]> OpenedAsync() => Page.EvaluateAsync<string[]>("window.opened");

    private Task ExpectOpenInTheReelAsync(string id, bool resting = true) => resting
        ? Page.WaitForFunctionAsync($"is => ({WhatTheMiddleHolds})(document.querySelector('{Reel}')) === is", $"{id} in the middle, {id} open")
        : Expect(Key(id)).ToHaveAttributeAsync("aria-selected", "true");

    private Task ExpectTheReelStaysOnAWholeJacketAsync() => Page.WaitForFunctionAsync("""
        () => {
          const rail = document.querySelector('#reel .rail'), frame = document.querySelector('#reel .frame').getBoundingClientRect(), open = rail.querySelector('[aria-selected=true] > .pic').getBoundingClientRect();
          const isWhole = Math.abs(open.left - frame.left) < 1 && Math.abs(open.width - frame.width) < 1;
          window.stood = isWhole && window.opened.length > 0 && rail.scrollLeft === window.stoodAt ? window.stood + 1 : 0; window.stoodAt = rail.scrollLeft; return window.stood > 30;
        }
        """);

    private Task ExpectOpenAsync(string id) => Page.WaitForFunctionAsync("""
        id => document.querySelector('.lies[data-pos=now]').dataset.key === id && document.querySelector('#line [data-chosen]').dataset.key === id
          && [...document.querySelectorAll('.piu-deck')].every(deck => deck.querySelector('[aria-selected=true]').dataset.key === id) && document.querySelector('.piu-swipeboards > .table').getAnimations().length === 0
        """, id);

    private Task ExpectTheFrameAroundAsync(string id) => Page.WaitForFunctionAsync(
        "id => { const [frame, key] = ['.cursor', `[data-key=${id}]`].map(each => document.querySelector(`#ladder .lines > ${each}`).getBoundingClientRect()); return ['left', 'top', 'width', 'height'].every(side => Math.abs(frame[side] - key[side]) < 1); }", id);

    private static async Task<(float X, float Y)> MiddleOfAsync(ILocator part)
    {
        var box = (await part.BoundingBoxAsync())!;
        return (box.X + box.Width / 2, box.Y + box.Height / 2);
    }

    private Task PullTheBoardByScriptAsync(int by, int millisecondsAStep, bool begins = true, bool lifts = true) => Page.EvaluateAsync("""
        async ({ by, pause, begins, lifts }) => {
          const board = document.querySelector('.piu-swipeboards'), box = board.getBoundingClientRect(), x = box.left + box.width / 2 - by / 2, y = box.top + 200, clock = begins ? performance.now() : window.lastAt; let at = clock;
          const send = (type, to) => { const e = new PointerEvent(type, { bubbles: true, cancelable: true, pointerId: 7, pointerType: 'touch', isPrimary: true, clientX: to, clientY: y }); Object.defineProperty(e, 'timeStamp', { value: at }); board.dispatchEvent(e); };
          if (begins) { send('pointerdown', x); for (let i = 1; i <= 10; i++) { at += pause; send('pointermove', x + by * i / 10); } window.lastX = x + by; window.lastAt = at; }
          if (lifts) send('pointerup', window.lastX); await new Promise(requestAnimationFrame);
        }
        """, new { by, pause = millisecondsAStep, begins, lifts });

    private Task RunAlongTheBarsByScriptAsync(string from, string to) => Page.EvaluateAsync("""
        async ([from, to]) => {
          const line = document.querySelector('.piu-activity'), bars = [...line.children], y = line.getBoundingClientRect().top + 8, [a, b] = [from, to].map(id => bars.findIndex(bar => bar.dataset.key === id));
          const send = (type, i) => { const at = bars[i].getBoundingClientRect(); bars[i].dispatchEvent(new PointerEvent(type, { bubbles: true, cancelable: true, pointerId: 7, pointerType: 'touch', isPrimary: true, clientX: at.left + at.width / 2, clientY: y })); };
          send('pointerdown', a); for (let i = a; i <= b; i++) { send('pointermove', i); await new Promise(requestAnimationFrame); } send('pointerup', b);
        }
        """, new[] { from, to });

    private async Task StopHereAsync(float x, float y)
    {
        await FramesAsync(10);
        for (var i = 0; i < 6; i++) await Page.Mouse.MoveAsync(x, y + i % 2);
    }

    private async Task FlickAsync(float x, float y, float by, int milliseconds, float down = 0)
    {
        const int steps = 10;
        var hand = await Page.Context.NewCDPSessionAsync(Page);
        var from = DateTimeOffset.UtcNow.AddMilliseconds(-milliseconds - 1).ToUnixTimeMilliseconds() / 1000d;
        var moves = new List<Task> { TouchAsync("touchStart", 0, 0) };
        for (var i = 1; i <= steps; i++) moves.Add(TouchAsync("touchMove", milliseconds * i / steps, i / (float)steps));
        moves.Add(TouchAsync("touchEnd", milliseconds + 1));
        await Task.WhenAll(moves);
        await hand.DetachAsync();
        return;

        Task TouchAsync(string type, int after, float? share = null) => hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
        {
            ["type"] = type, ["timestamp"] = from + after / 1000d,
            ["touchPoints"] = share == null ? Array.Empty<object>() : [new Dictionary<string, object> { ["x"] = x + by * share.Value, ["y"] = y + down * share.Value }]
        });
    }
}
