using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class TowersTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string LightsOn = "sky => [...sky.querySelectorAll('.own')].flatMap(own => [...own.children]).filter(light => light.checkVisibility() && +getComputedStyle(light).opacity > .5).length";
    private const string Tallest = "sky => Math.max(...[...sky.querySelectorAll('.house')].map(house => house.getBoundingClientRect().height))";
    private const string LinesOfItsName = "sign => { const range = document.createRange(); range.selectNodeContents(sign); return new Set([...range.getClientRects()].map(line => line.top)).size; }";

    private const string WhatShines = """
        sky => [...sky.querySelectorAll('.tower')].filter(tower => {
          const picture = tower.querySelector('canvas'), { data } = picture.getContext('2d').getImageData(0, 0, picture.width, picture.height);
          for (let at = 0; at < data.length; at += 4) if (data[at + 3] === 255 && Math.min(data[at], data[at + 1], data[at + 2]) > 110) return true;
          return false;
        }).map(tower => tower.dataset.name)
        """;

    private const string EveryStepBackAndWhatItAddsOrTakesAway = """
        sky => {
          const seen = [], watch = new MutationObserver(all => seen.push(...all)); watch.observe(document, { subtree: true, childList: true });
          for (let at = 110; at >= 0; at--) PIU.skyline.go(sky, at, true); seen.push(...watch.takeRecords()); return seen.length;
        }
        """;

    private ILocator Sky => Box("sky");

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASessionsOwnLightsAreLargeAndTheOthersAreOnePictureForEachTower(Engine engine)
    {
        await OpenStillAsync("TheMost", engine);

        var (own, towers) = (await Sky.EvaluateAsync<int>(LightsOn), await Tower().CountAsync());

        Assert.Equal(await Sky.EvaluateAsync<int>("sky => [...sky.querySelectorAll('.up')].filter(up => up.checkVisibility()).reduce((sum, up) => sum + +up.dataset.more, 0)"), own);
        Assert.InRange(own, 1, 99);
        await Expect(Sky.Locator("canvas")).ToHaveCountAsync(towers);
        Assert.Equal(0, await Sky.EvaluateAsync<int>(EveryStepBackAndWhatItAddsOrTakesAway));
        await Expect(Tower("Single 17").Locator(".piu-hide")).ToHaveTextAsync("Single 17: 3 passed, 3 new");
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
        await Sky.EvaluateAsync("sky => PIU.skyline.go(sky, 38, true)");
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

        await Expect(Tower("Single 17").Locator(".up")).ToHaveAttributeAsync("data-more", "+83");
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
        await Expect(Sky.Locator(".up:visible")).ToHaveCountAsync(0);
        await PressAsync("save");
        await Expect(Sky.Locator(".up:visible")).Not.ToHaveCountAsync(0);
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
    public async Task WithLessMotionTheyAreSimplyOn(Engine engine)
    {
        await OpenStillAsync("LiveTowers", engine);

        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
        Assert.Equal(38, await Sky.EvaluateAsync<int>(LightsOn));
    }

    private Task OpenStillAsync(string what, Engine engine, bool phone = false) => OpenAsync(what, engine, phone, page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

    private ILocator Tower(string? name = null) => Sky.Locator(name == null ? ".tower" : $".tower[data-name='{name}']");

    private async Task<LocatorBoundingBoxResult> StreetAsync(string name) => (await Sky.Locator($".street[aria-label={name}]").BoundingBoxAsync())!;
}
