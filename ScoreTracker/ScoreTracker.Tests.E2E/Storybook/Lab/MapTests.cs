using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class MapTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string MapScript = "lightmap";
    private const int LeastForAFinger = 34;

    private const string IsLaid = """
        () => { const map = document.getElementById('map'), canvas = map.querySelector('canvas'); return map.dataset.laid !== undefined && canvas.style.width === `${map.clientWidth}px` && !map.hasAttribute('data-flies'); }
        """;

    private const string GoThrough = """
        async ([finger, level]) => {
          const map = document.getElementById('map'), wrong = [], places = () => [...map.querySelectorAll('.places:not([hidden]) button')], still = async () => { do await new Promise(requestAnimationFrame); while (map.hasAttribute('data-flies')); };
          const words = button => { const all = [...button.querySelectorAll('.name, b')].map(part => part.getBoundingClientRect()).filter(({ width }) => width), at = { left: Math.min(...all.map(r => r.left)), right: Math.max(...all.map(r => r.right)), top: Math.min(...all.map(r => r.top)), bottom: Math.max(...all.map(r => r.bottom)) }; return at; };
          const touch = (a, b) => Math.min(a.right, b.right) - Math.max(a.left, b.left) > 1 && Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top) > 4;
          for (const inside of level ? [level] : [null, ...[...map.querySelectorAll('.places')].map(list => list.dataset.level).filter(Boolean)]) {
            PIU.lights.go(map, inside); await still(); const frame = map.getBoundingClientRect(), all = places().map(button => ({ button, key: button.dataset.of, words: words(button), box: button.getBoundingClientRect() })), back = inside && map.querySelector('.back').getBoundingClientRect();
            for (const { button, key, words: at, box } of all) {
              const where = `${key} in ${inside ?? 'the world'} at ${innerWidth}`, [cx, cy] = [box.x + box.width / 2, box.y + box.height / 2];
              if (Math.min(box.width, box.height) < finger) wrong.push(`${where} is ${box.width} by ${box.height}`); if (at.left < frame.left - 1 || at.right > frame.right + 1) wrong.push(`${where} sticks out`); if (back && touch(at, back)) wrong.push(`${where} is under the way back`);
              const said = button.querySelector('.piu-hide').textContent; if (!said.startsWith(`${button.dataset.name}, `)) wrong.push(`${where} is read as ${said}`); if (![button.dataset.name, button.dataset.letters].includes(button.querySelector('.name').textContent.replace('\n', ' '))) wrong.push(`${where} says ${button.querySelector('.name').textContent}`);
              if (document.elementFromPoint(cx, Math.min(cy, innerHeight - 1))?.closest('[data-of]') !== button && cy < innerHeight) wrong.push(`${where} is covered`);
            }
            all.forEach((a, i) => all.slice(i + 1).forEach(b => { if (touch(a.words, b.words)) wrong.push(`${a.key} and ${b.key} at ${innerWidth}`); }));
          }
          return wrong;
        }
        """;

    private const string InTheirLanguage = """
        language => {
          const map = document.getElementById('map'), countries = new Intl.DisplayNames(language, { type: 'region' }), top = { ja: ['アメリカ合衆国', 'カナダ', 'ラテンアメリカ', 'ヨーロッパ', '中東・アフリカ', 'アジア', 'オセアニア', '国際連合'], ko: ['미국', '캐나다', '라틴 아메리카', '유럽', '중동 및 아프리카', '아시아', '오세아니아', '유엔'] }[language];
          map.querySelectorAll('.places[data-level=""] button').forEach((button, at) => { button.dataset.name = top[at]; }); map.querySelectorAll('.places:not([data-level=""], [data-states]) button').forEach(button => { button.dataset.name = countries.of(button.dataset.of.toUpperCase()); });
          map.querySelector('[data-notset]').dataset.name = { ja: '未設定', ko: '설정 안 함' }[language]; map.querySelectorAll('.places .piu-hide').forEach(words => { words.firstChild.data = `${words.closest('button').dataset.name}, `; });
        }
        """;

    private const string WhereEverybodyIs = "() => [...document.querySelectorAll('#map .places:not([hidden]) button')].map(button => `${button.dataset.of} ${button.style.cssText}`)";

    private const string ByTheArrows = """
        () => {
          const buttons = [...document.querySelectorAll('#map .places:not([hidden]) button')], seen = new Set([buttons[0]]), next = [buttons[0]];
          while (next.length) { const from = next.pop(); for (const key of ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown']) { from.focus(); from.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true, cancelable: true })); const at = document.activeElement; if (!seen.has(at)) { seen.add(at); next.push(at); } } }
          return buttons.filter(button => !seen.has(button)).map(button => button.dataset.of);
        }
        """;

    private const string WritesDownWhatIsDrawn = """
        window.lines = []; window.lights = []; const pen = CanvasRenderingContext2D.prototype, { clearRect, bezierCurveTo, arc } = pen, isTheMaps = of => of.canvas.matches('#map > canvas');
        pen.clearRect = function (...all) { if (isTheMaps(this)) lines = lights = []; return clearRect.apply(this, all); }; pen.bezierCurveTo = function (...all) { lines.push(all.slice(4)); return bezierCurveTo.apply(this, all); };
        pen.arc = function (...all) { if (isTheMaps(this)) lights = [...lights, { x: all[0], y: all[1], color: this.fillStyle }]; return arc.apply(this, all); };
        """;

    private const string WhatIsLit = """
        () => {
          const map = document.getElementById('map').getBoundingClientRect(), pen = document.createElement('canvas').getContext('2d'); pen.fillStyle = getComputedStyle(document.getElementById('map')).getPropertyValue('--hue-6');
          return [...document.querySelectorAll('#map .places:not([hidden]) button')].map(button => { const at = button.getBoundingClientRect(), its = lights.filter(({ x, y }) => x + map.x > at.x && x + map.x < at.right && y + map.y > at.y && y + map.y < at.bottom), many = some => new Set(some.map(({ x, y }) => `${x} ${y}`)).size; return `${button.dataset.of} ${many(its)} ${many(its.filter(({ color }) => color === pen.fillStyle))}`; });
        }
        """;

    private const string WhereTheLinesEnd = """
        () => { const map = document.getElementById('map').getBoundingClientRect(); return [...document.querySelectorAll('#map .places:not([hidden]) button')].filter(button => { const at = button.getBoundingClientRect(); return lines.some(([x, y]) => Math.abs(map.x + x - at.x - at.width / 2) < 1 && Math.abs(map.y + y - at.bottom) < 1); }).map(button => button.dataset.of); }
        """;

    private const string CountsMeasuredNames = "window.measured = new Set(); const real = CanvasRenderingContext2D.prototype.measureText; CanvasRenderingContext2D.prototype.measureText = function (words) { measured.add(words); return real.call(this, words); };";

    private const string CountsTheSizesTried = """
        window.whenIdle = null; window.requestIdleCallback = work => { whenIdle = work; };
        window.tried = 0; const sizes = Object.getPrototypeOf(Object.getPrototypeOf((function* () {})())), { next } = sizes; sizes.next = function (...all) { tried++; return next.apply(this, all); };
        """;

    private const string OneFrameHasAnOldTime = "window.isLate = false; const frame = window.requestAnimationFrame; window.requestAnimationFrame = tell => frame(time => { const by = isLate ? 5000 : 0; isLate = false; tell(time - by); });";

    [Theory]
    [Trait("Verifies", "GAMELIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task NoTwoNamesTouchAndEveryPlaceHasRoomForAFingerOnAPhoneUnfoldedAndOnADesktop(Engine engine)
    {
        await OpenMapAsync(engine, before: WithLessMotion);

        foreach (var (width, height) in new[] { (390, 844), (750, 740), (1280, 820) })
        {
            await FoldToAsync(width, height);
            foreach (var stat in new[] { "played", "PUMBILITY" })
            {
                await Stat(stat).ClickAsync();
                Assert.Empty(await WrongAsync());
            }
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-030")]
    [InlineData(Engine.Chrome, "ja")]
    [InlineData(Engine.Safari, "ja")]
    [InlineData(Engine.Chrome, "ko")]
    [InlineData(Engine.Safari, "ko")]
    public async Task NoTwoNamesTouchInLanguagesWithWiderLetters(Engine engine, string language)
    {
        await OpenMapAsync(engine, before: WithLessMotion);
        await Page.EvaluateAsync(InTheirLanguage, language);

        foreach (var (width, height) in new[] { (390, 844), (750, 740), (1280, 820) })
        {
            await FoldToAsync(width, height);
            Assert.Empty(await WrongAsync());
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task All51StatesWithPlayersInThemFitAPhone(Engine engine)
    {
        await OpenMapAsync(engine, "EveryState", before: WithLessMotion);

        await FoldToAsync(390, 844);

        Assert.Equal(52, await Page.Locator("#map [data-level=us] button").CountAsync());
        Assert.Empty(await WrongAsync("us"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherStatOrDayChangesTheNumbersAndTheLightsWhereTheyAreAndNobodyIsAsked(Engine engine)
    {
        await OpenMapAsync(engine);
        var before = await Page.EvaluateAsync<string[]>(WhereEverybodyIs);
        var picture = await PictureAsync();
        await Expect(Of("europe")).ToContainTextAsync("99 played in the last 7 days");
        var asked = Asked.Count;

        await Stat("titles").ClickAsync();
        await Expect(Of("europe")).ToContainTextAsync("titles in the last 7 days");
        await Expect(Map).ToHaveAttributeAsync("data-earned", "");
        await Expect(Page.Locator("#map .legend")).ToHaveTextAsync("Each light is a player\ntoday\nlast 7 days\nthe others", new LocatorAssertionsToHaveTextOptions { UseInnerText = true });
        await StillAsync();
        var gold = await PictureAsync();
        await Page.Locator("#days .track").ScrollIntoViewIfNeededAsync();
        var bar = await Page.Locator("#days .bars > i").Nth(13).BoundingBoxAsync();
        await Page.Mouse.ClickAsync(bar!.X + bar.Width / 2, bar.Y + bar.Height - 1);
        await Expect(Of("europe")).ToContainTextAsync("titles that day");
        await Expect(Page.Locator("#map .legend")).ToHaveTextAsync("Each light is a player\nthat day\nthe week before\nthe others", new LocatorAssertionsToHaveTextOptions { UseInnerText = true });
        await StillAsync();

        Assert.Equal(3, new[] { picture, gold, await PictureAsync() }.Distinct().Count());
        Assert.Equal(before, await Page.EvaluateAsync<string[]>(WhereEverybodyIs));
        Assert.Equal(asked, Asked.Count);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-031")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressComesCloserInTwoThirdsOfASecondAndTheStatAndTheCommunityStay(Engine engine)
    {
        await OpenMapAsync(engine, before: page => page.Clock.InstallAsync());
        await Stat("titles").ClickAsync();
        await Of("Step Society").ClickAsync();
        await StopTheClockAsync();

        await Of("europe").ClickAsync();
        await Expect(Of("es")).ToBeVisibleAsync();
        await Page.Clock.RunForAsync(500);
        await Expect(Map).ToHaveAttributeAsync("data-flies", "");
        await Page.Clock.RunForAsync(300);
        await Expect(Map).Not.ToHaveAttributeAsync("data-flies", "");

        await Expect(Of("es")).ToContainTextAsync("9 from Step Society");
        await Expect(Of("Step Society")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Map).ToHaveAttributeAsync("data-earned", "");
        await Expect(Of("es")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Of("es")).ToContainTextAsync("titles in the last 7 days");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Of("europe")).ToBeFocusedAsync();
        await Expect(Page.Locator("#map .back")).ToBeHiddenAsync();
        Assert.Equal("[[null,\"Step Society\"],[\"europe\",\"Step Society\"],[\"europe\",null],[null,null]]", await HeardAsync());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-031")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ComingCloserIsSeenWhenItsFirstFrameIsLate(Engine engine)
    {
        await OpenMapAsync(engine, before: async page =>
        {
            await page.Clock.InstallAsync();
            await page.AddInitScriptAsync(OneFrameHasAnOldTime);
        });
        await StopTheClockAsync();

        await Page.EvaluateAsync("window.isLate = true");
        await Of("europe").ClickAsync();
        await Page.Clock.RunForAsync(200);

        Assert.False(await Page.EvaluateAsync<bool>("window.isLate"));
        await Expect(Map).ToHaveAttributeAsync("data-flies", "");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-031")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAnUnfoldedPhoneTheStatesTryNoSizeInVainAndAPressCarriesOnWhatHasBegun(Engine engine)
    {
        const int mostSizes = 6, begun = 2;
        await OpenMapAsync(engine, before: page => page.AddInitScriptAsync(CountsTheSizesTried));
        await FoldToAsync(750, 740);

        var alone = await TriedOnAPressAsync(0);
        var carriedOn = await TriedOnAPressAsync(begun);

        Assert.InRange(alone, begun + 1, mostSizes);
        Assert.Equal(alone - begun, carriedOn);

        async Task<int> TriedOnAPressAsync(int ahead)
        {
            await Page.ReloadAsync();
            await Page.WaitForFunctionAsync(IsLaid);
            await Page.WaitForFunctionAsync("window.whenIdle !== null");
            return await Page.EvaluateAsync<int>("ahead => { while (ahead--) whenIdle(); tried = 0; document.querySelector('#map [data-of=us]').click(); return tried; }", ahead);
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-031")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithLessMotionTheOtherLevelStandsThereAtOnceAndThreeWaysLeadBack(Engine engine)
    {
        await OpenMapAsync(engine, before: WithLessMotion);

        foreach (var back in new[] { ".back", ".globe button" })
        {
            Assert.False(await Of("europe").EvaluateAsync<bool>("europe => { europe.click(); return document.getElementById('map').hasAttribute('data-flies'); }"));
            await Expect(Of("fr")).ToBeVisibleAsync();
            await Page.Locator($"#map {back}").ClickAsync();
            await Expect(Of("fr")).ToBeHiddenAsync();
        }

        Assert.Equal("[[\"europe\",null],[null,null],[\"europe\",null],[null,null]]", await HeardAsync());
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheInsidesAreLaidOutBeforeAnybodyPresses(Engine engine)
    {
        await OpenMapAsync(engine, before: page => page.AddInitScriptAsync(CountsMeasuredNames));
        await Page.WaitForFunctionAsync("['Spain 18', 'Brazil 60', 'Fiji'].every(name => measured.has(name))");
        await Page.EvaluateAsync("() => new Promise(done => (window.requestIdleCallback ?? setTimeout)(done))");

        Assert.False(await Page.Locator("#map [data-level=europe]").IsVisibleAsync());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachPlaceHasALightForEachPlayerAndAsManyBrightOnesAsItIsTold(Engine engine)
    {
        await OpenMapAsync(engine, before: page => page.AddInitScriptAsync(WritesDownWhatIsDrawn));
        await StillAsync();

        Assert.Equal(["us 224 18", "ca 63 3", "latin-america 438 29", "europe 431 25", "middle-east-and-africa 48 9", "asia 235 9", "oceania 102 13", "un 2 0"], await Page.EvaluateAsync<string[]>(WhatIsLit));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-030")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheArrowKeysGetToEveryPlaceOfEveryLevelAndAlongTheRow(Engine engine, bool phone)
    {
        await OpenMapAsync(engine, phone: phone);

        foreach (var level in new[] { null, "us", "latin-america", "europe", "middle-east-and-africa", "asia", "oceania" })
        {
            await GoAsync(level);
            Assert.Empty(await Page.EvaluateAsync<string[]>(ByTheArrows));
            await Expect(Page.Locator("#map .places:not([hidden]) button[tabindex='0']")).ToHaveCountAsync(1);
        }

        await Of("world").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Of("Step Society")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Expect(Of("Arrow Theory")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressBetweenTwoPlacesGoesToTheNearerOne(Engine engine)
    {
        await OpenMapAsync(engine);
        var box = await Of("un").BoundingBoxAsync();

        await Page.Mouse.ClickAsync(box!.X - 12, box.Y + box.Height / 2);

        await Expect(Of("un")).ToHaveAttributeAsync("aria-pressed", "true");
        await Of("un").ClickAsync();
        await Expect(Of("un")).ToHaveAttributeAsync("aria-pressed", "false");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task LinesRunToWhereTheMembersOfACommunityLiveAndFromWorldToEveryPlaceThatIsLit(Engine engine)
    {
        await OpenMapAsync(engine, before: page => page.AddInitScriptAsync(WritesDownWhatIsDrawn));

        await Stat("titles").ClickAsync();
        Assert.Empty(await LinesToAsync());
        await Of("Step Society").ClickAsync();
        Assert.Equal(["us", "ca", "latin-america", "europe", "oceania"], await LinesToAsync());
        await Of("world").ClickAsync();
        Assert.Equal(["us", "ca", "latin-america", "europe", "middle-east-and-africa", "asia", "oceania"], await LinesToAsync());

        async Task<string[]> LinesToAsync()
        {
            await FramesAsync(2);
            return await Page.EvaluateAsync<string[]>(WhereTheLinesEnd);
        }
    }

    [Theory]
    [InlineData(Engine.Chrome, ReducedMotion.NoPreference)]
    [InlineData(Engine.Safari, ReducedMotion.NoPreference)]
    [InlineData(Engine.Chrome, ReducedMotion.Reduce)]
    [InlineData(Engine.Safari, ReducedMotion.Reduce)]
    public async Task ALightThatWaitsFliesToItsPlaceAndTheMapComesAsCloseAsThatTakes(Engine engine, ReducedMotion motion)
    {
        await OpenAsync("LiveMap", engine, before: page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = motion }));
        await Page.WaitForFunctionAsync(IsLaid);
        await Page.EvaluateAsync("() => { window.flown = false; new MutationObserver(() => { flown ||= !document.querySelector('#map .fly').hidden; }).observe(document.querySelector('#map .fly'), { attributes: true }); }");
        await Page.Locator("#map .waiting").ClickAsync();
        await ExpectOpenAsync("homes");

        await PressAsync("lives-us-or");

        await Expect(Box("home-holds")).ToHaveTextAsync("us-or");
        await Expect(Box("inside-holds")).ToHaveTextAsync("us");
        await Expect(Box("picked-holds")).ToHaveTextAsync("us-or");
        await Expect(Of("us-or")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Of("us-or")).ToContainTextAsync("your state");
        await Expect(Page.Locator("#map .waiting")).ToHaveCountAsync(0);
        Assert.Equal(motion == ReducedMotion.NoPreference, await Page.EvaluateAsync<bool>("window.flown"));
        await Expect(Page.Locator("#map .fly")).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-031")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItComesCloserBeforeTheServerKnowsAndNoRedrawTakesItBack(Engine engine)
    {
        await OpenAsync("LiveMap", engine);
        await Page.WaitForFunctionAsync(IsLaid);
        Line.Hold();

        await Of("europe").ClickAsync();
        await Of("es").ClickAsync();
        await Expect(Of("es")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Box("inside-holds")).ToHaveTextAsync("nothing");
        Line.LetGo();
        await Expect(Box("inside-holds")).ToHaveTextAsync("europe");
        await Expect(Box("picked-holds")).ToHaveTextAsync("es");
        await TicksAsync(2);

        await Expect(Of("es")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Of("fr")).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutTheLineAMapThePageListensToStaysWhereItIs(Engine engine)
    {
        await OpenAsync("LiveMap", engine);
        await Page.WaitForFunctionAsync(IsLaid);
        await LoseTheLineAsync();
        await Expect(Of("europe")).ToHaveAttributeAsync("aria-disabled", "true");

        await Page.EvaluateAsync("document.querySelector('#map .places').dispatchEvent(new MouseEvent('click', { bubbles: true, clientX: 200, clientY: 300 }))");
        await Expect(Of("europe")).ToBeVisibleAsync();

        await BringTheLineBackAsync();
        await Of("europe").ClickAsync();
        await Expect(Box("inside-holds")).ToHaveTextAsync("europe");
    }

    [Theory]
    [Trait("Verifies", "CMAP-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task UnfoldingAPhoneKeepsWhereTheReaderIsAndWhatIsOn(Engine engine)
    {
        await OpenMapAsync(engine);
        await FoldToAsync(390, 844);
        await Stat("titles").ClickAsync();
        await GoAsync("fr");
        var before = await Of("fr").GetAttributeAsync("style");

        await FoldToAsync(750, 740);

        Assert.NotEqual(before, await Of("fr").GetAttributeAsync("style"));
        await Expect(Of("fr")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Of("fr")).ToContainTextAsync("titles in the last 7 days");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatStrangersTypedAndAScriptHandsOverIsWordsAndNothingElse(Engine engine)
    {
        await OpenMapAsync(engine);

        await Page.EvaluateAsync("typed => PIU.lights.places(document.getElementById('map'), [{ of: typed, figure: typed, words: typed, bright: 1, lit: 0 }, { of: 'pe', figure: typed, words: typed, bright: 1, lit: 0 }], false, false)", Maps.Stranger);
        await GoAsync("latin-america");
        await GoAsync(Maps.Stranger);

        await Expect(Of("pe")).ToContainTextAsync($"1 from {Maps.Stranger}");
        await Expect(Page.Locator("#map .row button b").Last).ToHaveTextAsync(Maps.Stranger);
        await Expect(Page.Locator("#map img")).ToHaveCountAsync(0);
        Assert.True(await Page.EvaluateAsync<bool>("window.strangers === undefined"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFaceComesUpBesideALightOfItsPlaceAndMakesWayForWhatIsPicked(Engine engine)
    {
        await OpenMapAsync(engine);
        var face = Page.Locator("#map > .face > .piu-face");

        await Page.EvaluateAsync("PIU.lights.face(document.getElementById('map'), 'cl', document.getElementById('face'))");
        await Expect(face).ToBeVisibleAsync();
        var (at, home) = (await face.BoundingBoxAsync(), await Of("latin-america").BoundingBoxAsync());
        Assert.InRange(at!.X + at.Width / 2, home!.X - at.Width, home.X + home.Width + at.Width);
        Assert.InRange(at.Y + at.Height / 2, home.Y - at.Height, home.Y + home.Height + at.Height);

        await Of("ca").ClickAsync();
        await Expect(face).ToBeHiddenAsync();
        await Of("ca").ClickAsync();
        await Expect(face).ToBeVisibleAsync();
        await Page.EvaluateAsync("PIU.lights.face(document.getElementById('map'), null, null)");
        await Expect(face).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADiscIsDrawnAgainWithOtherCountsAndHasALightForEach(Engine engine)
    {
        const string countLights = "() => { const disc = document.getElementById('disc'), x = disc.getContext('2d'), mid = disc.width / 2, alphas = []; for (let turn = 0; turn < 360; turn += 2) { const at = turn * Math.PI / 180, pixel = x.getImageData(mid + Math.cos(at) * disc.width * .2, mid + Math.sin(at) * disc.width * .2, 1, 1).data; alphas.push(pixel[3] > 100); } return alphas.filter((isOn, i) => isOn && !alphas.at(i - 1)).length; }";
        await OpenMapAsync(engine);
        Assert.Equal(4, await Page.EvaluateAsync<int>(countLights));

        await Page.EvaluateAsync("document.getElementById('disc').dataset.lights = 3");

        await FramesAsync(2);
        Assert.Equal(3, await Page.EvaluateAsync<int>(countLights));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItsScriptComesOnlyWhereAMapIsAndOnlyOnce(Engine engine)
    {
        var scripts = new List<string>();
        await OpenAsync("Lights", engine, before: page =>
        {
            page.Request += (_, request) => { if (request.Url.Contains(MapScript, StringComparison.Ordinal)) scripts.Add(request.Url); };
            return Task.CompletedTask;
        });
        await FramesAsync(5);
        Assert.Empty(scripts);

        await Page.GotoAsync("/Lab/Map");
        await Page.WaitForFunctionAsync(IsLaid);
        await Page.EvaluateAsync("() => { const again = document.getElementById('map').cloneNode(true); again.id = 'again'; document.querySelector('main').append(again); }");
        await Expect(Page.Locator("#again[data-laid]")).ToBeVisibleAsync();
        Assert.Single(scripts);
    }

    private static Task WithLessMotion(IPage page) => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });

    private ILocator Map => Box("map");

    private ILocator Of(string key) => Page.Locator($"#map [data-of='{key}']");

    private ILocator Stat(string word) => Box("stats").Locator("li > button").Filter(new LocatorFilterOptions { HasText = word });

    private Task<string> HeardAsync() => Page.EvaluateAsync<string>("JSON.stringify(window.heard)");

    private Task<string> PictureAsync() => Page.EvaluateAsync<string>("document.querySelector('#map canvas').toDataURL()");

    private Task<string[]> WrongAsync(string? level = null) => Page.EvaluateAsync<string[]>(GoThrough, new object?[] { LeastForAFinger, level });

    private async Task OpenMapAsync(Engine engine, string which = "Map", bool phone = false, Func<IPage, Task>? before = null)
    {
        await OpenAsync(which, engine, phone, before);
        await Page.WaitForFunctionAsync(IsLaid);
    }

    private async Task GoAsync(string? key)
    {
        await Page.EvaluateAsync("key => PIU.lights.go(document.getElementById('map'), key)", key);
        await Page.WaitForFunctionAsync(IsLaid);
    }

    private async Task FoldToAsync(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await FramesAsync(3);
        await Page.WaitForFunctionAsync(IsLaid);
    }

    private Task StillAsync() => Page.EvaluateAsync("async () => { const canvas = document.querySelector('#map canvas'), frame = () => new Promise(requestAnimationFrame); for (let was = '', same = 0; same < 4;) { await frame(); const now = canvas.toDataURL(); same = now === was ? same + 1 : 0; was = now; } }").WaitAsync(LongerThanItEverTakes);
}
