using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class RecapTests(StorybookFixture storybook) : RecapTest(storybook)
{
    private const string SizeOfTheTitle = "(({ fontSize, fontStretch }) => `${fontSize} ${fontStretch}`)(getComputedStyle(document.querySelector('.s.ending h2')))";
    private const string AShareSheet = """
        Object.defineProperty(Navigator.prototype, 'canShare', { configurable: true, value: () => true });
        Object.defineProperty(Navigator.prototype, 'share', { configurable: true, value: async told => {
          window.shared = [told.title, told.url ?? 'no address', ...(told.files ?? []).map(file => `${file.type} ${file.size}`)].join(' | ');
        } });
        """;

    private ILocator Share => Page.Locator(".ending button.share");

    private Task StopAfterScreensAsync(double screens) => Page.EvaluateAsync("screens => document.querySelector('.deck').scrollBy({ top: innerHeight * screens, behavior: 'instant' })", screens);

    private Task PushTheTrackpadAsync()
    {
        const int peak = 140;
        const int twoArriveAsOne = 45;
        var sizes = new[] { .15, .4, .7, .9 }.Concat(Enumerable.Range(0, 180).Select(i => Math.Exp(-i / 36.0))).Select(share => Math.Max(1, Math.Round(peak * share))).ToArray();
        sizes[twoArriveAsOne] *= 2;
        return Page.EvaluateAsync("""
            sizes => {
              const began = window.pushed = Math.max(performance.now(), window.pushed ?? 0) + 60_000;
              sizes.forEach((size, i) => {
                const wheel = new WheelEvent('wheel', { deltaY: size, bubbles: true, cancelable: true });
                Object.defineProperty(wheel, 'timeStamp', { value: began + i * 16 });
                document.elementFromPoint(innerWidth / 2, innerHeight / 2).dispatchEvent(wheel);
              });
            }
            """, sizes);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheWheelTheKeysAndTheButtonGoOneSlideOnOrBack(Engine engine)
    {
        await OpenRecapAsync(engine);
        await Page.Mouse.MoveAsync(700, 400);

        await Page.Mouse.WheelAsync(0, 100);
        await ExpectSlideAsync(People);
        await Page.Mouse.WheelAsync(0, -100);
        await ExpectSlideAsync(Opening);
        await Page.Locator(".step").ClickAsync();
        await ExpectSlideAsync(People);
        foreach (var (back, on, to) in new[] { ("ArrowUp", "ArrowDown", People), ("PageUp", "PageDown", People), ("ArrowLeft", "ArrowRight", People), ("Home", "Space", People), ("Home", "End", Ending) })
        {
            await Page.Keyboard.PressAsync(back);
            await ExpectSlideAsync(Opening);
            await Page.Keyboard.PressAsync(on);
            await ExpectSlideAsync(to);
        }

        await Page.EvaluateAsync("() => { dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' })); document.querySelector('.step').click(); }");
        await ExpectSlideAsync(People);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    public async Task OnePushOfATrackpadGoesOneSlideHoweverLongItRunsOut(Engine engine)
    {
        await OpenRecapAsync(engine, before: page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

        await PushTheTrackpadAsync();
        await ExpectSlideAsync(People);
        await PushTheTrackpadAsync();
        await ExpectSlideAsync(Places);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    public async Task ASlideTallerThanTheScreenIsReadToItsFootFirstAndPastTheLastFootThereIsNowhereToGo(Engine engine)
    {
        await OpenRecapAsync(engine, height: 500);

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectTheFootOfAsync(Opening);
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlideAsync(People);
        await PushTheTrackpadAsync();
        await ExpectTheFootOfAsync(People);
        await PushTheTrackpadAsync();
        await ExpectSlideAsync(Places);

        await Page.Keyboard.PressAsync("End");
        await ExpectSlideAsync(Ending);
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectTheFootOfAsync(Ending);
        await PushTheTrackpadAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await FramesAsync(5);
        await ExpectTheFootOfAsync(Ending);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AScrollThatStopsBetweenTwoSlidesComesToRestOnOne(Engine engine)
    {
        await OpenRecapAsync(engine, width: 390, height: 844);
        await StopAfterScreensAsync(.6);
        await ExpectSlideAsync(People);
        Assert.Empty(await WhatScrollsAndFillsTheWindowAsync());
        await DoorOf(People).ClickAsync();
        await Expect(Sheet).ToBeVisibleAsync();
        Assert.Empty(await WhatScrollsAndFillsTheWindowAsync());

        Task<string[]> WhatScrollsAndFillsTheWindowAsync() => Page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('body *')].filter(part => {
              const { left, top, width, height } = part.getBoundingClientRect();
              return /auto|scroll/.test(getComputedStyle(part).overflowY) && Math.abs(left) < 2 && Math.abs(top) < 2 && Math.abs(width - innerWidth) < 2 && Math.abs(height - innerHeight) < 2;
            }).map(part => part.className)
            """);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    public async Task OnAPhoneOnItsSideASwipeStopsAtTheFootBeforeTheNextSlide(Engine engine)
    {
        await OpenRecapAsync(engine, width: 844, height: 390);
        await StopAfterScreensAsync(1.2);
        await ExpectTheFootOfAsync(Opening);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task FoldingAndTurningKeepTheSlideAndFitItsTitleAsIfItHadBeenOpenedThatBig(Engine engine)
    {
        await OpenRecapAsync(engine, width: 750, height: 740);
        var unfolded = await SizeOfTheTitleAsync();
        await OpenItAgainAsync(844, 390);
        var turned = await SizeOfTheTitleAsync();
        await OpenItAgainAsync(390, 844);
        Assert.Equal(3, new[] { unfolded, turned, await SizeOfTheTitleAsync() }.Distinct().Count());

        await Page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = ".ending.in h2 { animation: narrow 600s } @keyframes narrow { from, to { font-stretch: 50% } }" });
        await Page.Keyboard.PressAsync("End");
        await Expect(Page.Locator(".s.ending.in")).ToHaveCountAsync(1);
        await TurnToAsync(750, 740);
        await ExpectTheTitleAsync(unfolded);
        await ExpectSlideAsync(Ending);
        await TurnToAsync(844, 390);
        await ExpectTheTitleAsync(turned);
        await ExpectSlideAsync(Ending);

        await GoToAsync(People);
        await DoorOf(People).ClickAsync();
        await SheetCalled("People").Locator("text=KESTREL").ClickAsync();
        await Expect(SheetCalled("KESTREL")).ToBeVisibleAsync();
        await TurnToAsync(360, 740);
        await Page.WaitForFunctionAsync("() => [...document.querySelectorAll('dialog')].every(page => page.scrollWidth <= page.clientWidth && (title => title.scrollWidth <= title.clientWidth + 1)(page.querySelector('h2')))");
        await Page.EvaluateAsync("() => document.querySelectorAll('dialog').forEach(page => page.close())");
        await ExpectSlideAsync(People);

        Task<string> SizeOfTheTitleAsync() => Page.EvaluateAsync<string>(SizeOfTheTitle);

        Task ExpectTheTitleAsync(string size) => Page.WaitForFunctionAsync($"size => {SizeOfTheTitle} === size", size);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    public async Task ALongNameAndALongTitleGetSmallerUntilTheyFitTheirLinesAlsoForWhoeverGetsThereFirst(Engine engine)
    {
        await OpenRecapAsync(engine, Recaps.LongName, 360, 740);
        await GoToAsync(Ending);
        var asPrepared = await Page.EvaluateAsync<string>(SizeOfTheTitle);
        Assert.Empty(await WhatIsCutAsync());

        await Page.AddInitScriptAsync("window.requestIdleCallback = () => 0;");
        await Page.ReloadAsync();
        await Page.WaitForFunctionAsync("document.querySelector('.life .at') !== null");
        await Page.Keyboard.PressAsync("End");
        await ExpectSlideAsync(Ending);
        Assert.Equal(asPrepared, await Page.EvaluateAsync<string>(SizeOfTheTitle));

        await GoToAsync(People);
        await DoorOf(People).ClickAsync();
        await SheetCalled("People").Locator("text=KESTREL").ClickAsync();
        await Expect(SheetCalled("KESTREL")).ToBeVisibleAsync();
        Assert.Empty(await WhatIsCutAsync());

        Task<string[]> WhatIsCutAsync() => Page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll(':is(.opening, .ending, dialog) :is(h2, .np [data-fit])')].filter(title => {
              const words = document.createRange(); words.selectNodeContents(title);
              const lines = [...words.getClientRects()];
              return lines.some(line => line.right > innerWidth + 1) || title.scrollWidth > title.clientWidth + 1 || new Set(lines.map(line => Math.round(line.top))).size > +title.dataset.fit;
            }).map(title => title.textContent)
            """);
    }

    [Theory]
    [Trait("Verifies", "DECK-019")]
    [InlineData(Engine.Chrome)]
    public async Task ASlideArrivesOnceAndThenStandsStill(Engine engine)
    {
        await OpenRecapAsync(engine);
        await Expect(Page.Locator(".s.people")).ToHaveClassAsync("s people wait");
        await Page.EvaluateAsync("() => { const people = document.querySelector('.s.people'); window.came = []; new MutationObserver(() => window.came.push(people.className)).observe(people, { attributeFilter: ['class'] }); }");

        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Page.Locator(".s.people")).ToHaveClassAsync("s people");
        await Page.Keyboard.PressAsync("ArrowUp");
        await ExpectSlideAsync(Opening);
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlideAsync(People);

        Assert.Equal(["s people in", "s people"], await Page.EvaluateAsync<string[]>("window.came"));
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
    }

    [Theory]
    [Trait("Verifies", "DECK-019")]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "Y26-024")]
    [InlineData(Engine.Chrome)]
    public async Task WithLessMotionNothingMoves(Engine engine)
    {
        await OpenRecapAsync(engine, before: async page =>
        {
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
            await page.Clock.InstallAsync();
        });

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlideAsync(People);
        Assert.Equal(0, await Page.EvaluateAsync<int>(WhatMoves));
        await DoorOf(People).ClickAsync();
        await Expect(Sheet).ToBeVisibleAsync();
        Assert.Equal(0, await Page.EvaluateAsync<int>(WhatMoves));
        await Page.Keyboard.PressAsync("Escape");

        await GoToAsync(Numbers);
        await Page.Clock.RunForAsync(20_000);
        await Expect(Page.Locator(".numbers .two")).ToBeHiddenAsync();
        await Page.Locator(".numbers .lps label").Nth(1).ClickAsync();
        await Expect(Page.Locator(".numbers .two")).ToBeVisibleAsync();
        Assert.Equal(0, await Page.EvaluateAsync<int>(WhatMoves));

        await GoToAsync(TheSet);
        var atOnce = await Page.EvaluateAsync<double>("() => { dispatchEvent(new KeyboardEvent('keydown', { key: 'PageDown', cancelable: true })); return document.querySelector('.set .run').scrollTop; }");
        await Expect(Page.Locator(".set .no .p0")).ToHaveTextAsync("6");
        Assert.Equal(atOnce, await Page.EvaluateAsync<double>("document.querySelector('.set .run').scrollTop"));
        Assert.Equal(0, await Page.EvaluateAsync<int>(WhatMoves));
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [InlineData(Engine.Chrome)]
    public async Task TheArrowsBelongToAChoiceReachedWithTheKeysAndToTheDeckOtherwise(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(Places);
        var choices = Page.Locator(".places input");

        await DoorOf(Places).FocusAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(choices.Nth(1)).ToBeCheckedAsync();
        await ExpectSlideAsync(Places);
        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlideAsync(Numbers);

        await GoToAsync(Places);
        await Page.Locator(".places label").First.ClickAsync();
        await Expect(choices.First).ToBeCheckedAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlideAsync(Numbers);
        await Expect(choices.First).ToBeCheckedAsync();
    }

    [Theory]
    [Trait("Verifies", "Y26-024")]
    [InlineData(Engine.Chrome)]
    public async Task TheMachinesNumbersCountUpToWhatThePageArrivedWithAndItGoesOverOnceByItselfAndNeverAfterAPress(Engine engine)
    {
        const string counters = "[...document.querySelectorAll('.numbers .one .ct')].map(counter => [...counter.querySelectorAll('use')].map(place => `${place.getAttribute('href')} ${place.getAttribute('x')} ${place.className.baseVal}`).join(', ')).join('; ')";
        await OpenRecapAsync(engine, before: page => page.Clock.InstallAsync());
        var asTheyArrived = await Page.EvaluateAsync<string>(counters);
        await StopTheClockAsync();

        await Page.EvaluateAsync("() => document.querySelector('.deck').scrollTo({ top: document.querySelector('.s.numbers').offsetTop, behavior: 'instant' })");
        await Page.WaitForFunctionAsync($"counters => {counters} !== counters", asTheyArrived);
        await Page.Clock.RunForAsync(3_000);
        Assert.Equal(asTheyArrived, await Page.EvaluateAsync<string>(counters));
        await ExpectItShowsAsync("one");
        await UntilItGoesOverAsync();
        await PressTheLampOfAsync("one");
        await Page.Clock.RunForAsync(60_000);
        await ExpectItShowsAsync("one");

        await Page.ReloadAsync();
        await Page.Clock.RunForAsync(1_000);
        await Page.EvaluateAsync("() => document.querySelector('.deck').scrollTo({ top: document.querySelector('.s.numbers').offsetTop, behavior: 'instant' })");
        await Expect(Page.Locator(".s.numbers:not(.wait)")).ToHaveCountAsync(1);
        await PressTheLampOfAsync("two");
        await ExpectItShowsAsync("two");
        await PressTheLampOfAsync("one");
        await Page.Clock.RunForAsync(60_000);
        await ExpectItShowsAsync("one");

        async Task UntilItGoesOverAsync()
        {
            for (var tries = 0; tries < 60 && !await Page.Locator(".numbers .lps input").Nth(1).IsCheckedAsync(); tries++) await Page.Clock.RunForAsync(1_000);
            await ExpectItShowsAsync("two");
        }

        async Task ExpectItShowsAsync(string side)
        {
            foreach (var each in new[] { "one", "two" }) await Expect(Page.Locator($".numbers .{each}")).ToHaveCSSAsync("visibility", each == side ? "visible" : "hidden");
        }

        Task PressTheLampOfAsync(string side) => Page.Locator(".numbers .lps label").Nth(side == "one" ? 0 : 1).ClickAsync();
    }

    [Theory]
    [Trait("Verifies", "DECK-025")]
    [InlineData(Engine.Chrome, "", $"NIGHTJAR’s 2026 | {SampleRecaps.Address} | image/png 3")]
    [InlineData(Engine.Chrome, Recaps.Private, "NIGHTJAR’s 2026 | no address | image/png 3")]
    public async Task APhonesShareSheetGetsThePictureAndTheAddressAndThePrivatePlayersThePictureAlone(Engine engine, string what, string gets)
    {
        await OpenRecapAsync(engine, what, 390, 844, async page =>
        {
            await page.AddInitScriptAsync(AShareSheet);
            await page.RouteAsync("**/Card.png**", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "image/png", BodyBytes = [1, 2, 3] }));
        }, phone: true);
        await GoToAsync(Ending);

        await Share.ClickAsync();

        await Page.WaitForFunctionAsync("window.shared");
        Assert.Equal(gets, (await Page.EvaluateAsync<string>("window.shared")).Replace(Line.Address.ToString().TrimEnd('/'), "", StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Verifies", "DECK-025")]
    [InlineData(Engine.Chrome)]
    public async Task WithoutAShareSheetTheAddressIsCopiedAndTheButtonSaysSoForAMoment(Engine engine)
    {
        await OpenRecapAsync(engine, before: page => page.AddInitScriptAsync("window.copied = []; Object.defineProperty(navigator, 'clipboard', { value: { writeText: async text => { copied.push(text); } } });"));
        await GoToAsync(Ending);

        await Share.ClickAsync();
        await Expect(Share.Locator(".done")).ToBeVisibleAsync();
        Assert.Equal([new Uri(Line.Address, SampleRecaps.Address).ToString()], await Page.EvaluateAsync<string[]>("copied"));
        await Expect(Share.Locator(".ask")).ToBeVisibleAsync();
        await Expect(Share.Locator(".done")).ToBeHiddenAsync();

        await OpenRecapPrivatelyAsync();
        await Expect(Share).ToBeHiddenAsync();

        async Task OpenRecapPrivatelyAsync()
        {
            await Page.GotoAsync($"/Lab/Recap/{Recaps.Private}");
            await UntilItIsReadyAsync();
            await GoToAsync(Ending);
        }
    }

    [Theory]
    [Trait("Verifies", "Y26OTHER-016")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    public async Task ThePageTheyLeftOpenTurnsIntoTheirRecapOnceItIsThere(Engine engine, bool comesBackToTheTab)
    {
        const int untilItAsksAgain = 15_000;
        await OpenRecapAsync(engine, Recaps.Waiting, before: page => page.Clock.InstallAsync());
        await Page.EvaluateAsync("() => { window.isTheSamePage = true; }");
        await AskedAgainAsync(StopTheClockAsync);
        for (var times = 0; times < 3; times++)
        {
            await AskedAgainAsync(() => Page.Clock.RunForAsync(untilItAsksAgain));
            await AskedAgainAsync(() => Page.Clock.FastForwardAsync(5 * 60_000));
        }

        Assert.True(await Page.EvaluateAsync<bool>("window.isTheSamePage"));
        await Page.Context.AddCookiesAsync([new Cookie { Name = Recaps.IsThere, Value = "yes", Url = Line.Address.ToString() }]);
        if (comesBackToTheTab) await Page.EvaluateAsync("() => document.dispatchEvent(new Event('visibilitychange'))");
        else await Page.Clock.RunForAsync(untilItAsksAgain);

        await Expect(Page.Locator(".s.opening h2")).ToHaveTextAsync("Your year");
        Assert.False(await Page.EvaluateAsync<bool>("window.isTheSamePage === true"));

        Task AskedAgainAsync(Func<Task> asTimePasses) => Page.RunAndWaitForResponseAsync(asTimePasses, answer => answer.Url.EndsWith($"/{Recaps.Waiting}", StringComparison.Ordinal));
    }
}
