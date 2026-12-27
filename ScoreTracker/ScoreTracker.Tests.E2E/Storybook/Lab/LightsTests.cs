using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class LightsTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Now = "now";
    private const int FourWeeks = 28;

    private static readonly string[] EveryDayThenNow = [.. Enumerable.Range(0, FourWeeks).Reverse().Select(ago => $"{ago}"), Now];

    private const string WhereABarIs = "([id, ago]) => { const at = document.querySelectorAll(`#${id} .bars > i`)[27 - ago].getBoundingClientRect(); return [at.x + at.width / 2, at.y + at.height - 1]; }";
    private const string WhereAFaceIs = "at => { const its = document.querySelectorAll('#faces li > button')[at].getBoundingClientRect(); return [its.x + its.width / 2, its.y + its.height / 2]; }";
    private const string FramesUntilItRedrewThreeTimes = """
        () => new Promise(done => {
          const seen = [], ticks = document.getElementById('ticks'), from = +ticks.textContent;
          const look = () => { const now = [...document.querySelectorAll('#stats [aria-pressed=true] > span')].map(on => on.textContent).join(' and '); if (seen.at(-1) !== now) seen.push(now); if (+ticks.textContent > from + 3) done(seen); else requestAnimationFrame(look); }; look();
        })
        """;

    private const string KeepsWhatItShows = "window.shown = []; document.addEventListener('dayshown', e => shown.push(e.detail.to ?? 'now'));";

    private const string WritesDownWhatTheScriptStarts = """
        window.started = [];
        const note = what => { if (new Error().stack.includes('lights.js')) started.push(what); };
        for (const name of ['MutationObserver', 'ResizeObserver']) { const Real = window[name]; window[name] = class extends Real { constructor(tell) { super(tell); note(name); } }; }
        for (const name of ['setInterval', 'requestAnimationFrame']) { const real = window[name].bind(window); window[name] = (...all) => { note(name); return real(...all); }; }
        """;

    [Theory]
    [Trait("Verifies", "LIB-029")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AStatIsOnBeforeTheServerKnowsAndASecondPressGoesBackToTheFirst(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        Line.Hold();

        await Stat("stats", "titles").ClickAsync();
        await Expect(On("stats")).ToContainTextAsync("titles");
        await Expect(Box("stats-holds")).ToHaveTextAsync("Played");
        Line.LetGo();
        await Expect(Box("stats-holds")).ToHaveTextAsync("Titles");

        await Stat("stats", "titles").ClickAsync();
        await Expect(On("stats")).ToContainTextAsync("played");
        await Expect(Box("stats-holds")).ToHaveTextAsync("Played");
        foreach (var stat in new[] { "titles", "PUMBILITY", "passes" }) await Stat("stats", stat).ClickAsync();
        Assert.Equal(["passes"], await Page.EvaluateAsync<string[]>(FramesUntilItRedrewThreeTimes).WaitAsync(LongerThanItEverTakes));
        await Expect(Box("stats-holds")).ToHaveTextAsync("Passes");
        await Expect(Box("stats")).ToHaveAttributeAsync("data-earned", "");
    }

    [Theory]
    [Trait("Verifies", "LIB-029")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheFifthIsStillInSightAndOnWhenTheNumbersGrow(Engine engine)
    {
        await OpenAsync("LiveLights", engine, phone: true);
        await Stat("stats", "folder").EvaluateAsync("fifth => { fifth.closest('ul').scrollLeft += fifth.getBoundingClientRect().right - fifth.closest('ul').getBoundingClientRect().right; }");
        await Stat("stats", "folder").ClickAsync();
        await Expect(Box("stats-holds")).ToHaveTextAsync("Folders");
        var before = await Stat("stats", "folder").EvaluateAsync<double>("fifth => fifth.offsetLeft");

        await PressAsync("more");
        await Expect(On("stats")).ToContainTextAsync("+100,000");

        Assert.True(await Stat("stats", "folder").EvaluateAsync<double>("fifth => fifth.offsetLeft") > before + 60);
        await Page.WaitForFunctionAsync("() => { const on = document.querySelector('#stats [aria-pressed=true]').getBoundingClientRect(), row = document.querySelector('#stats ul').getBoundingClientRect(); return on.left >= row.left - 1 && on.right <= row.right + 1; }");
    }

    [Theory]
    [Trait("Verifies", "LIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABarADragAndTheArrowsMoveItWithoutTheServerWhichHearsOnlyWhereItCameToRest(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        Line.Hold();

        await PressBarAsync("days", 14);
        await Expect(Says("days")).ToHaveTextAsync("Sat 12 Dec · 16 players");
        await Expect(Slider("days")).ToHaveAttributeAsync("aria-valuetext", "Saturday 12 December, 16 players");
        await MoveToBarAsync("days", 14);
        await Page.Mouse.DownAsync();
        foreach (var ago in new[] { 12, 9, 5, 2 }) await MoveToBarAsync("days", ago);
        await Expect(Says("days")).ToHaveTextAsync("Thu 24 Dec · 9 players");
        await Page.Mouse.UpAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Says("days")).ToHaveTextAsync("Yesterday · 9 players");
        await Expect(Box("days-holds")).ToHaveTextAsync(Now);

        Line.LetGo();
        await Expect(Box("heard-holds")).ToHaveTextAsync("14 2 1");
        await Button("Back to now").First.ClickAsync();
        await Expect(Says("days")).ToHaveTextAsync("Last 7 days");
        await Expect(Slider("days")).ToBeFocusedAsync();
        await Expect(Box("days-holds")).ToHaveTextAsync(Now);
        await Expect(Box("days").GetByText("Back to now")).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TodayIsABarLikeAnyOtherAndThePageCanMoveItToo(Engine engine)
    {
        await OpenAsync("LiveLights", engine);

        await PressBarAsync("days", 0);
        await Expect(Says("days")).ToHaveTextAsync("Today · 8 players");
        await PressBarAsync("days", 27);
        await Expect(Box("days-holds")).ToHaveTextAsync("27");

        await PressAsync("back");
        await Expect(Says("days")).ToHaveTextAsync("Today · 8 players");
    }

    [Theory]
    [Trait("Verifies", "LIB-030")]
    [InlineData(Engine.Chrome, ReducedMotion.NoPreference, 240)]
    [InlineData(Engine.Safari, ReducedMotion.NoPreference, 240)]
    [InlineData(Engine.Chrome, ReducedMotion.Reduce, 700)]
    [InlineData(Engine.Safari, ReducedMotion.Reduce, 700)]
    public async Task ItPlaysOnlyWhenPressedADayAtATimeUntilNow(Engine engine, ReducedMotion motion, int eachDay)
    {
        await OpenAsync("Lights", engine, before: async page =>
        {
            await page.Clock.InstallAsync();
            await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = motion });
            await page.AddInitScriptAsync(KeepsWhatItShows);
        });
        await Page.Clock.PauseAtAsync(DateTime.UtcNow.AddHours(1));
        await Page.Clock.RunForAsync(60_000);
        Assert.Empty(await ShownAsync());

        await PlayAsync("Play the last four weeks");
        await Page.Clock.RunForAsync(eachDay * 3);
        Assert.Equal(EveryDayThenNow.Take(4), await ShownAsync());
        await Page.Clock.RunForAsync(eachDay * FourWeeks);

        Assert.Equal(EveryDayThenNow, await ShownAsync());
        await Expect(Says("own-days")).ToHaveTextAsync("Last 7 days");

        await PlayAsync("Play the last four weeks");
        await PlayAsync("Pause");
        await Page.Clock.RunForAsync(eachDay * 5);
        await Expect(Says("own-days")).ToHaveTextAsync("Sun 29 Nov · 17 players");
    }

    [Theory]
    [Trait("Verifies", "LIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATapMovesItAndAFingerOnItsWayDownThePageDoesNot(Engine engine)
    {
        await OpenAsync("Lights", engine, phone: true, page => page.AddInitScriptAsync(KeepsWhatItShows));
        var (x, y) = await WhereAsync(WhereABarIs, new object[] { "own-days", 6 });
        if (engine == Engine.Chrome)
        {
            await PullDownFromAsync(y, 120);
            Assert.Empty(await ShownAsync());
            (x, y) = await WhereAsync(WhereABarIs, new object[] { "own-days", 6 });
        }

        await Page.Touchscreen.TapAsync(x, y);

        await Expect(Says("own-days")).ToHaveTextAsync("Sun 20 Dec · 17 players");
    }

    [Theory]
    [Trait("Verifies", "LIB-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADragTheBrowserTakesForAScrollGoesBackAndTheStripStillFollowsThePage(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        await Page.EvaluateAsync("() => { document.addEventListener('pointerdown', e => { window.finger = e.pointerId; }, true); }");
        foreach (var id in new[] { "own-days", "days" })
        {
            await PressBarAsync(id, 14);
            await Page.Mouse.DownAsync();
            await MoveToBarAsync(id, 9);
            await Expect(Says(id)).ToHaveTextAsync("Thu 17 Dec · 3 players");
            await Page.EvaluateAsync("() => { document.dispatchEvent(new PointerEvent('pointercancel', { pointerId: finger })); }");
            await Expect(Says(id)).ToHaveTextAsync("Sat 12 Dec · 16 players");
            await Page.Mouse.UpAsync();
        }

        await PressAsync("back");

        await Expect(Says("days")).ToHaveTextAsync("Today · 8 players");
        await Expect(Says("own-days")).ToHaveTextAsync("Sat 12 Dec · 16 players");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutTheLineOnlyThoseThePageListensToGoQuiet(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        await LoseTheLineAsync();
        await Expect(Stat("stats", "titles")).ToHaveAttributeAsync("aria-disabled", "true");

        await PressBarAsync("days", 14);
        await PressBarAsync("own-days", 14);
        await Stat("own-stats", "titles").ClickAsync();

        await Expect(Says("own-days")).ToHaveTextAsync("Sat 12 Dec · 16 players");
        await Expect(On("own-stats")).ToContainTextAsync("titles");
        await Expect(Says("days")).ToHaveTextAsync("Last 7 days");
        await Expect(On("stats")).ToContainTextAsync("played");

        await BringTheLineBackAsync();
        await TicksAsync(1);
        await Expect(Says("own-days")).ToHaveTextAsync("Sat 12 Dec · 16 players");
        await PressBarAsync("days", 3);
        await Expect(Box("days-holds")).ToHaveTextAsync("3");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AScriptOfThePageHandsOverNumbersAndNoRedrawTakesThemBack(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        await Page.EvaluateAsync("""
            () => {
              const row = document.getElementById('own-stats'), strip = document.getElementById('own-days');
              PIU.lights.stats(row, { Played: { figure: '9', words: 'played' }, Titles: { figure: '+1', words: 'title' }, Folders: { figure: null, words: 'folders cleared' } }); PIU.lights.go(row, 'Titles');
              PIU.lights.days(strip, [...document.querySelectorAll('#own-days .bars > i')].map((_, at) => ({ count: at, words: `+${at} titles` })), true); PIU.lights.go(strip, 7);
            }
            """);
        await TicksAsync(2);

        var words = (await Box("own-stats").Locator("li:not([hidden]) > button").AllInnerTextsAsync()).Select(each => string.Join(' ', each.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))).ToArray();
        Assert.Equal(["9 played", "+1 title", "folders cleared"], words);
        await Expect(On("own-stats")).ToContainTextAsync("title");
        await Expect(Says("own-days")).ToHaveTextAsync("Sat 19 Dec · +20 titles");
        await Expect(Box("own-days")).ToHaveAttributeAsync("data-earned", "");
        Assert.Equal("Saturday 19 December", await Page.EvaluateAsync<string>("PIU.lights.dayName(document.getElementById('own-days'), 7, true)"));
    }

    [Theory]
    [Trait("Verifies", "LIB-031")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task NotNowTakesTheQuestionAwayBeforeTheServerHasHeard(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        Line.Hold();

        await Button("Not now").ClickAsync();
        await Expect(Box("ask")).ToBeHiddenAsync();
        await Expect(Box("asks-holds")).ToHaveTextAsync("0");

        Line.LetGo();
        await Expect(Box("asks-holds")).ToHaveTextAsync("1");
        await Expect(Box("ask")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheQuestionIsOneLineOnAWidePageAndTheButtonGoesUnderItOnAPhone(Engine engine, bool phone)
    {
        await OpenAsync("Lights", engine, phone);

        var (words, button) = (await Box("ask").Locator("p").BoundingBoxAsync(), await Box("ask").Locator(".piu-btn").BoundingBoxAsync());

        if (phone) Assert.True(button!.Y >= words!.Y + words.Height && Math.Abs(button.X - words.X) < 1);
        else Assert.True(button!.X >= words!.X + words.Width && Math.Abs(button.Y + button.Height / 2 - words.Y - words.Height / 2) < 1);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-029")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheLastToPlayStandsInTheMiddleAndTheOthersFurtherOut(Engine engine, bool phone)
    {
        await OpenAsync("Lights", engine, phone);

        var far = await Page.EvaluateAsync<double[]>("() => { const all = document.querySelector('#faces ul').getBoundingClientRect(), ratio = all.width / all.height; return [...document.querySelectorAll('#faces li')].map(li => { const at = li.getBoundingClientRect(); return Math.hypot((at.x + at.width / 2 - all.x - all.width / 2) / Math.min(3.4, ratio), at.y + at.height / 2 - all.y - all.height / 2); }); }");

        Assert.Equal(26, far.Length);
        Assert.True(far[0] < 1, $"the first is {far[0]} from the middle");
        Assert.True(far.Take(8).Average() < far.Skip(8).Take(9).Average() && far.Skip(8).Take(9).Average() < far.Skip(17).Average(), string.Join(" ", far));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-029")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressBesideAFacePicksItAndOneAmongTheSmallLightsPicksOneOfThem(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        Line.Hold();
        var (x, y) = await WhereAsync(WhereAFaceIs, 3);

        await Page.Mouse.ClickAsync(x + 15, y);
        await Expect(Page.Locator("#faces [aria-current]")).ToHaveTextAsync("Luzia, 7h ago");
        await Expect(Box("faces-holds")).ToHaveTextAsync("ZEROMISS");
        Line.LetGo();
        await Expect(Box("faces-holds")).ToHaveTextAsync("Luzia");

        var picked = await Page.EvaluateAsync<int[]>("""
            () => {
              const field = document.getElementById('faces'), all = field.getBoundingClientRect(), heard = new Set(), hear = e => { heard.add(+e.detail.to); e.stopImmediatePropagation(); }; document.addEventListener('lightpicked', hear, true);
              for (let x = all.x + 10; x < all.right; x += 12) for (let y = all.y + 10; y < all.bottom; y += 12) field.dispatchEvent(new MouseEvent('click', { bubbles: true, clientX: x, clientY: y }));
              document.removeEventListener('lightpicked', hear, true); return [...heard];
            }
            """);
        Assert.True(picked.Count(at => at >= 26) > 60, $"{picked.Count(at => at >= 26)} of the 82 small lights were picked");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-029")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowKeysGoFromFaceToFaceAndTheTabKeyGoesOn(Engine engine)
    {
        await OpenAsync("LiveLights", engine);
        await Page.Locator("#faces li > button").First.FocusAsync();

        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Box("faces-holds")).ToHaveTextAsync("PADAWAN");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Expect(Box("faces-holds")).ToHaveTextAsync("TWISTR");
        await TicksAsync(2);

        await Expect(Page.Locator("#faces li > button").Nth(1)).ToBeFocusedAsync();
        await Expect(Page.Locator("#faces li > button[tabindex='0']")).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "LIB-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheLightsBehindTheFacesTakeTheColorOfAnotherMix(Engine engine)
    {
        await OpenAsync("Lights", engine);

        var colors = await Page.EvaluateAsync<string[]>("""
            async () => {
              const canvas = document.querySelector('#faces canvas'), middle = () => [...canvas.getContext('2d').getImageData(canvas.width / 2 | 0, canvas.height / 2 | 0, 1, 1).data].join(' '), was = middle();
              document.documentElement.dataset.mix = 'xx'; await new Promise(done => setTimeout(done)); return [was, middle()];
            }
            """);

        Assert.NotEqual(colors[0], colors[1]);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhereNoneOfThemIsNothingStarts(Engine engine)
    {
        await OpenAsync("Rows", engine, before: page => page.AddInitScriptAsync(WritesDownWhatTheScriptStarts));
        await FramesAsync(5);
        Assert.Empty(await StartedAsync());

        await Page.GotoAsync("/Lab/Lights");
        await FramesAsync(5);
        Assert.Contains("ResizeObserver", await StartedAsync());

        Task<string[]> StartedAsync() => Page.EvaluateAsync<string[]>("window.started");
    }

    private ILocator Stat(string id, string word) => Box(id).Locator("li > button").Filter(new LocatorFilterOptions { HasText = word });

    private ILocator On(string id) => Box(id).Locator("[aria-pressed=true]");

    private ILocator Says(string id) => Box(id).Locator("output");

    private ILocator Slider(string id) => Box(id).Locator("input");

    private Task PlayAsync(string name) => Box("own-days").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name }).ClickAsync();

    private Task<string[]> ShownAsync() => Page.EvaluateAsync<string[]>("window.shown");

    private async Task MoveToBarAsync(string id, int ago)
    {
        var (x, y) = await WhereAsync(WhereABarIs, new object[] { id, ago });
        await Page.Mouse.MoveAsync(x, y);
    }

    private async Task PressBarAsync(string id, int ago)
    {
        await Box(id).ScrollIntoViewIfNeededAsync();
        var (x, y) = await WhereAsync(WhereABarIs, new object[] { id, ago });
        await Page.Mouse.ClickAsync(x, y);
    }

    private async Task<(float X, float Y)> WhereAsync(string script, object given)
    {
        var at = await Page.EvaluateAsync<float[]>(script, given);
        return (at[0], at[1]);
    }
}
