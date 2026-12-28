using Microsoft.Playwright;
using ScoreTracker.Storybook;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class TowersTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string LightsOn = "sky => [...sky.querySelectorAll('.own')].flatMap(own => [...own.children]).filter(light => light.checkVisibility({ visibilityProperty: true }) && +getComputedStyle(light).opacity > .5).length";
    private const string Tallest = "sky => Math.max(...[...sky.querySelectorAll('.house')].map(house => house.getBoundingClientRect().height))";
    private const string LinesOfItsName = "sign => { const range = document.createRange(); range.selectNodeContents(sign); return new Set([...range.getClientRects()].map(line => line.top)).size; }";

    private const string WhatShines = """
        sky => [...sky.querySelectorAll('.tower')].filter(tower => {
          const picture = tower.querySelector('canvas'), read = () => picture.getContext('2d').getImageData(0, 0, picture.width, picture.height).data;
          const readAgainWhenTheEngineGaveUp = tries => { try { return read(); } catch (e) { if (e.name !== 'InvalidStateError' || !tries) throw e; return readAgainWhenTheEngineGaveUp(tries - 1); } }, data = readAgainWhenTheEngineGaveUp(3);
          for (let at = 0; at < data.length; at += 4) if (data[at + 3] === 255 && Math.min(data[at], data[at + 1], data[at + 2]) > 110) return true;
          return false;
        }).map(tower => tower.dataset.name)
        """;

    private const string EveryStepBackAndWhatItAddsOrTakesAway = """
        sky => {
          const seen = [], watch = new MutationObserver(all => seen.push(...all)); watch.observe(document, { subtree: true, childList: true });
          for (let at = 110; at >= 0; at--) PIU.skyline.go(sky, at, { isHeld: true }); seen.push(...watch.takeRecords()); return seen.length;
        }
        """;

    private const string WritesDownWhatTheScriptStarts = """
        window.started = [];
        const note = what => { if (new Error().stack.includes('skyline.js')) started.push(what); };
        for (const name of ['MutationObserver', 'ResizeObserver']) { const Real = window[name]; window[name] = class extends Real { constructor(tell) { super(tell); note(name); } }; }
        for (const name of ['setInterval', 'setTimeout', 'requestAnimationFrame']) { const real = window[name].bind(window); window[name] = (...all) => { note(name); return real(...all); }; }
        """;

    private const string TheServersOwnPartsTakeOver = """
        text => {
          const page = new DOMParser().parseFromString(text, 'text/html');
          for (const id of ['sky', 'strip']) document.getElementById(id).replaceWith(document.adoptNode(page.getElementById(id)));
        }
        """;

    private const string AtRest = "Press or drag to go back";
    private const string WhereABarIs = "at => { const bar = document.querySelectorAll('#strip .bars > i')[at].getBoundingClientRect(); return [bar.x + bar.width / 2, bar.bottom - 4]; }";

    private ILocator Sky => Box("sky");

    private ILocator Strip => Box("strip");

    private ILocator Slider => Strip.Locator("input");

    private ILocator Says => Strip.Locator(".say");

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASessionsOwnLightsAreLargeAndTheOthersAreOnePictureForEachTower(Engine engine)
    {
        await OpenStillAsync("TheMost", engine);

        var (own, towers) = (await Sky.EvaluateAsync<int>(LightsOn), await Tower().CountAsync());

        Assert.Equal(await Sky.EvaluateAsync<int>("sky => [...sky.querySelectorAll('.now')].filter(now => now.checkVisibility({ visibilityProperty: true })).reduce((sum, now) => sum + +now.dataset.more, 0)"), own);
        Assert.InRange(own, 1, 99);
        await Expect(Sky.Locator("canvas")).ToHaveCountAsync(towers);
        Assert.Equal(0, await Sky.EvaluateAsync<int>(EveryStepBackAndWhatItAddsOrTakesAway));
        await Expect(Tower("Single 17").Locator(".now")).ToHaveAttributeAsync("data-more", "+3");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABetterScoreMakesItsSmallLightShineInThatSessionAlone(Engine engine)
    {
        await OpenStillAsync("Towers", engine);
        var better = await Sky.EvaluateAsync<string[][]>("sky => [38, 39].map(at => [...sky.querySelectorAll('.tower')].filter(tower => JSON.parse(tower.dataset.better).some(([session]) => session === at)).map(tower => tower.dataset.name))");
        Assert.All(better, Assert.NotEmpty);
        Assert.NotEqual(better[0], better[1]);

        Assert.Equal(better[1], await Sky.EvaluateAsync<string[]>(WhatShines));
        await Sky.EvaluateAsync("sky => PIU.skyline.go(sky, 38, { isHeld: true })");
        Assert.Equal(better[0], await Sky.EvaluateAsync<string[]>(WhatShines));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task SevenHundredAtOnceAreNoTallerThanOneAndStayOnTheScreen(Engine engine)
    {
        await OpenStillAsync("TheMost", engine, phone: true);
        var (few, usual) = (await Sky.EvaluateAsync<double>(Tallest), (await Sky.BoundingBoxAsync())!.Height);
        await Page.CloseAsync();

        await OpenStillAsync("AllAtOnce", engine, phone: true);

        await Expect(Tower("Single 17").Locator(".now")).ToHaveAttributeAsync("data-more", "+83");
        Assert.Equal(768, await Sky.EvaluateAsync<int>(LightsOn));
        Assert.InRange(await Sky.EvaluateAsync<double>(Tallest), 40, few + 1);
        Assert.InRange((await Sky.BoundingBoxAsync())!.Height, 100, usual + 1);
        Assert.True(await Page.EvaluateAsync<bool>("() => [...document.querySelectorAll('#sky .own > i, #sky .sign')].every(part => { const at = part.getBoundingClientRect(); return at.left >= 0 && at.right <= innerWidth; }) && document.documentElement.scrollWidth <= innerWidth"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheStreetsStandSideBySideOnADeskAndOneOverTheOtherOnAPhone(Engine engine)
    {
        await OpenStillAsync("Towers", engine);
        var (singles, doubles) = (await StreetAsync("Singles"), await StreetAsync("Doubles"));
        Assert.True(doubles.X >= singles.X + singles.Width && Math.Abs(doubles.Y + doubles.Height - singles.Y - singles.Height) < 1);
        Assert.Equal(1, await Tower("Co-op").Locator("b").EvaluateAsync<int>(LinesOfItsName));

        await Page.SetViewportSizeAsync(320, 800);
        await Page.WaitForFunctionAsync("() => { const [one, other] = [...document.querySelectorAll('#sky .street')].map(street => street.getBoundingClientRect()); return other.top >= one.bottom && other.left === one.left; }");

        Assert.Equal(2, await Tower("Co-op").Locator("b").EvaluateAsync<int>(LinesOfItsName));
        await Page.WaitForFunctionAsync("() => [...document.querySelectorAll('#sky .tower')].every(({ children: [plot] }) => Math.abs(plot.querySelector('canvas').getBoundingClientRect().width - plot.getBoundingClientRect().width - 12) < 1)");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheTowersAreOneStopAndTheArrowKeysGoFromOneToTheNext(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);
        await Tower("Single 10").FocusAsync();
        foreach (var (key, on) in new[] { ("ArrowLeft", "Single 10"), ("ArrowRight", "Single 11"), ("End", "Co-op"), ("ArrowRight", "Co-op"), ("ArrowLeft", "Double 24"), ("Home", "Single 10"), ("ArrowDown", "Single 11") })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(Tower(on)).ToBeFocusedAsync();
        }

        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("pressed-holds")).ToHaveTextAsync("Single 11");
        await TicksAsync(1);
        await Expect(Tower("Single 11")).ToBeFocusedAsync();
        Assert.Equal(["Single 11"], await Sky.EvaluateAsync<string[]>("sky => [...sky.querySelectorAll('.tower[tabindex=\"0\"]')].map(tower => tower.dataset.name)"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThoseAnImportAddsGoOnOneAfterTheOtherAndThoseBeforeStay(Engine engine)
    {
        await OpenAsync("LiveTowers", engine);
        await PressAsync("read");
        await Expect(Sky.Locator(".now:visible")).ToHaveCountAsync(0);
        await PressAsync("save");
        await Expect(Sky.Locator(".now:visible")).Not.ToHaveCountAsync(0);
        await Page.EvaluateAsync("() => Promise.all(document.getAnimations().map(each => each.finished))").WaitAsync(LongerThanItEverTakes);
        Assert.Equal(10, await Sky.EvaluateAsync<int>(LightsOn));

        await Page.EvaluateAsync("() => { const real = Element.prototype.animate; window.waits = []; Element.prototype.animate = function (moves, how) { if (this.matches('.own > i')) waits.push(how.delay); return real.call(this, moves, how); }; }");
        await PressAsync("save");
        await Page.WaitForFunctionAsync("() => waits.length > 0");

        Assert.Equal(Enumerable.Range(0, 10).Select(at => at * 60), await Page.EvaluateAsync<int[]>("waits"));
        await Page.WaitForFunctionAsync($"() => ({LightsOn})(document.getElementById('sky')) === 20");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhileAnImportReadsALightGoesOverThemAndThePageOutlivesIt(Engine engine)
    {
        await OpenAsync("LiveTowers", engine);

        await Sky.EvaluateAsync("sky => { sky.dataset.busy = ''; }");

        await Page.WaitForFunctionAsync("() => [...document.querySelectorAll('#sky .tower')].every(tower => tower.getAnimations().some(light => light.currentTime > 2000))");
        Assert.Equal("Singles", await Sky.Locator(".street").First.GetAttributeAsync("aria-label"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithLessMotionTheyAreSimplyOn(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);

        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
        Assert.Equal(38, await Sky.EvaluateAsync<int>(LightsOn));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task PulledBackTheTowersFollowWithoutTheServerAndLettingGoNamesTheSession(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);
        var (session, shown) = (SampleSessions.Forty.Bars[20], SampleSessions.Forty.Streets.SelectMany(street => street.Towers).Select(tower => $"{tower.Name}: {tower.Lights.Count(light => light.Session <= 20)} passed"));
        Line.Hold();

        await MoveToBarAsync(39);
        await Page.Mouse.DownAsync();
        foreach (var at in new[] { 33, 26, 20 }) await MoveToBarAsync(at);
        await Expect(Says).ToHaveTextAsync(session.Words);
        Assert.Equal(session.New, await Sky.EvaluateAsync<int>(LightsOn));
        await Expect(Strip.Locator("[data-now]")).ToHaveCountAsync(1);
        Assert.Empty(Asked);

        await Page.Mouse.UpAsync();
        await Expect(Says).ToHaveTextAsync(session.Words);
        Assert.Equal(shown, (await Tower().Locator(".piu-hide").AllInnerTextsAsync()).Select(words => words.Split(',')[0]));
        await Expect(Box("heard-holds")).ToHaveTextAsync("");

        Line.LetGo();
        await Expect(Box("heard-holds")).ToHaveTextAsync("20");
        await Expect(Box("at-holds")).ToHaveTextAsync("20");
        await Expect(Says).ToHaveTextAsync(AtRest);
        Assert.Equal(session.New, await Sky.EvaluateAsync<int>(LightsOn));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachPressOfAnArrowKeyHomeOrEndPicks(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);
        await Slider.FocusAsync();

        foreach (var (key, at) in new[] { ("ArrowLeft", 38), ("ArrowLeft", 37), ("ArrowRight", 38), ("Home", 0), ("End", 39) })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(Box("at-holds")).ToHaveTextAsync($"{at}");
            await Expect(Slider).ToHaveAttributeAsync("aria-valuetext", SampleSessions.Forty.Bars[at].Words);
            Assert.Equal(SampleSessions.Forty.Bars[at].New, await Sky.EvaluateAsync<int>(LightsOn));
        }

        await Expect(Box("heard-holds")).ToHaveTextAsync("38 37 38 0 39");
        await Expect(Slider).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-023")]
    public async Task AFingerOnItsWayDownThePageScrollsItAndOneThatGoesSidewaysPulls()
    {
        await OpenStillAsync("Towers", Engine.Chrome, phone: true);
        var (x, y) = await WhereAsync(20);

        await Page.EvaluateAsync("() => { window.rested = new Promise(done => addEventListener('scrollend', () => done(scrollY), { once: true })); }");
        await FingerAsync((x, y), (x, y - 100), (x, y - 200));
        Assert.InRange(await Page.EvaluateAsync<double>("() => window.rested").WaitAsync(LongerThanItEverTakes), 100, 200);
        await Expect(Slider).ToHaveJSPropertyAsync("value", "39");
        await Expect(Says).ToHaveTextAsync(AtRest);

        (x, y) = await WhereAsync(20);
        await Page.EvaluateAsync("() => { window.shown = []; document.addEventListener('sessionshown', e => shown.push(e.detail.at)); }");
        await FingerAsync((x, y), (x - 7, y), (x - 87, y));
        await Expect(Says).ToHaveTextAsync(SampleSessions.Forty.Bars[10].Words);
        Assert.Equal("10", await Page.EvaluateAsync<string>("[...new Set(shown)].join()"));
        Assert.Equal(SampleSessions.Forty.Bars[10].New, await Sky.EvaluateAsync<int>(LightsOn));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATapPicksAndTheBarThatIsLookedAtIsMarkedHoweverLowItIs(Engine engine)
    {
        await OpenStillAsync("Towers", engine, phone: true);
        var (x, y) = await WhereAsync(20);

        await Page.Touchscreen.TapAsync(x, y);

        await Expect(Says).ToHaveTextAsync(SampleSessions.Forty.Bars[20].Words);
        var mark = await Strip.Locator("[data-now]").EvaluateAsync<double[]>("bar => [bar.getBoundingClientRect().height, parseFloat(getComputedStyle(bar, '::before').height), bar.parentElement.getBoundingClientRect().height]");
        Assert.InRange(mark[0], 2, 8);
        Assert.InRange(mark[1], mark[2] - 2, mark[2]);

        (x, y) = await WhereAsync(40);
        Assert.Equal("dashed", await Strip.Locator("[data-next]").EvaluateAsync<string>("place => getComputedStyle(place).borderTopStyle"));
        await Page.Touchscreen.TapAsync(x, y);
        await Expect(Says).ToHaveTextAsync(SampleSessions.Forty.Bars[39].Words);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APullTheBrowserTakesAwayGoesBackAndThePageCanMoveItToo(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);
        await Page.EvaluateAsync("() => { document.addEventListener('pointerdown', e => { window.finger = e.pointerId; }, true); }");
        await MoveToBarAsync(39);
        await Page.Mouse.DownAsync();
        await MoveToBarAsync(12);
        await Expect(Says).ToHaveTextAsync(SampleSessions.Forty.Bars[12].Words);

        await Page.EvaluateAsync("() => { document.dispatchEvent(new PointerEvent('pointercancel', { pointerId: finger })); }");
        await Expect(Says).ToHaveTextAsync(AtRest);
        Assert.Equal(SampleSessions.Forty.Bars[39].New, await Sky.EvaluateAsync<int>(LightsOn));
        await Page.Mouse.UpAsync();

        await PressAsync("fifth");
        await Expect(Slider).ToHaveJSPropertyAsync("value", "4");
        await Page.WaitForFunctionAsync($"() => ({LightsOn})(document.getElementById('sky')) === {SampleSessions.Forty.Bars[4].New}");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhenTheLivePageTakesOverDuringAPullItsTowersStayOnItsSession(Engine engine)
    {
        await OpenStillAsync("TwentyFirst", engine);
        await MoveToBarAsync(20);
        await Page.Mouse.DownAsync();
        await MoveToBarAsync(12);
        await Expect(Says).ToHaveTextAsync(SampleSessions.Forty.Bars[12].Words);

        var again = await Page.APIRequest.GetAsync(Page.Url);
        await Page.EvaluateAsync(TheServersOwnPartsTakeOver, await again.TextAsync());
        await MoveToBarAsync(8);
        await MoveToBarAsync(5);
        await Page.Mouse.UpAsync();
        await FramesAsync(2);

        await Expect(Slider).ToHaveJSPropertyAsync("value", "20");
        await Expect(Says).ToHaveTextAsync(AtRest);
        Assert.Equal(SampleSessions.Forty.Bars[20].New, await Sky.EvaluateAsync<int>(LightsOn));

        await Page.Mouse.DownAsync();
        await Page.Mouse.UpAsync();
        await Expect(Says).ToHaveTextAsync(SampleSessions.Forty.Bars[5].Words);
        Assert.Equal(SampleSessions.Forty.Bars[5].New, await Sky.EvaluateAsync<int>(LightsOn));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnImportsSessionIsTheLastBarAndItsLightsComeOn(Engine engine)
    {
        await OpenAsync("LiveTowers", engine);
        await PressAsync("before");
        await Expect(Slider).ToHaveJSPropertyAsync("value", "20");
        await Expect(Slider).ToHaveAttributeAsync("max", "38");
        await Expect(Strip.Locator("[data-next]")).ToHaveCountAsync(1);

        await PressAsync("save");

        await Expect(Slider).ToHaveJSPropertyAsync("value", "39");
        await Page.WaitForFunctionAsync($"() => ({LightsOn})(document.getElementById('sky')) === 10");
        Assert.Equal("39", await Strip.EvaluateAsync<string>("strip => [...strip.querySelectorAll('.bars > i')].flatMap((bar, at) => bar.hasAttribute('data-now') ? [at] : []).join()"));
        await Expect(Strip.Locator("[data-next]")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAnswerToAnEarlierPickDoesntTakeTheTowersBack(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);
        Line.Hold();
        foreach (var at in new[] { 9, 30 })
        {
            await MoveToBarAsync(at);
            await Page.Mouse.DownAsync();
            await Page.Mouse.UpAsync();
        }

        await Page.EvaluateAsync($$"""() => { window.seen = new Set(); const look = () => { seen.add(({{LightsOn}})(document.getElementById('sky'))); requestAnimationFrame(look); }; look(); }""");
        Line.LetGo();
        await Expect(Box("heard-holds")).ToHaveTextAsync("9 30");
        await Expect(Says).ToHaveTextAsync(AtRest);

        Assert.Equal([SampleSessions.Forty.Bars[30].New], await Page.EvaluateAsync<int[]>("[...seen]"));
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutTheLineTheBarsThePageListensToGoQuiet(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);
        await LoseTheLineAsync();
        await Expect(Slider).ToHaveAttributeAsync("aria-disabled", "true");

        await MoveToBarAsync(12);
        await Page.Mouse.DownAsync();
        await Page.Mouse.UpAsync();
        await Expect(Slider).ToHaveJSPropertyAsync("value", "39");

        await BringTheLineBackAsync();
        await MoveToBarAsync(12);
        await Page.Mouse.DownAsync();
        await Page.Mouse.UpAsync();
        await Expect(Box("at-holds")).ToHaveTextAsync("12");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhereThereAreNoTowersNothingStarts(Engine engine)
    {
        await OpenAsync("Rows", engine, before: page => page.AddInitScriptAsync(WritesDownWhatTheScriptStarts));
        await FramesAsync(5);
        Assert.Empty(await StartedAsync());

        await Page.GotoAsync("/Lab/Towers");
        await FramesAsync(5);
        Assert.Contains("ResizeObserver", await StartedAsync());

        Task<string[]> StartedAsync() => Page.EvaluateAsync<string[]>("window.started");
    }

    private Task OpenStillAsync(string what, Engine engine, bool phone = false) => OpenAsync(what, engine, phone, page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

    private ILocator Tower(string? name = null) => Sky.Locator(name == null ? ".tower" : $".tower[data-name='{name}']");

    private async Task<LocatorBoundingBoxResult> StreetAsync(string name) => (await Sky.Locator($".street[aria-label={name}]").BoundingBoxAsync())!;

    private async Task<(float X, float Y)> WhereAsync(int bar)
    {
        var at = await Page.EvaluateAsync<float[]>(WhereABarIs, bar);
        return (at[0], at[1]);
    }

    private async Task MoveToBarAsync(int bar)
    {
        var (x, y) = await WhereAsync(bar);
        await Page.Mouse.MoveAsync(x, y);
    }

    private async Task FingerAsync(params (float X, float Y)[] way)
    {
        var hand = await Page.Context.NewCDPSessionAsync(Page);
        await TouchAsync("touchStart", way[0]);
        foreach (var at in way.Skip(1)) await TouchAsync("touchMove", at);
        await FramesAsync(10);
        await TouchAsync("touchMove", way[^1]);
        await TouchAsync("touchEnd");
        await hand.DetachAsync();
        return;

        async Task TouchAsync(string type, (float X, float Y)? at = null)
        {
            await hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = type, ["touchPoints"] = at is { } point ? [new Dictionary<string, object> { ["x"] = point.X, ["y"] = point.Y }] : Array.Empty<object>() });
            await FramesAsync(2);
        }
    }
}
