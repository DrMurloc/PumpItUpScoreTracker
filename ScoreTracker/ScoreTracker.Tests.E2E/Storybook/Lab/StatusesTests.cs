using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class StatusesTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const double AHair = 1;

    private const string WhereTheLinesAre = """
        const BESIDE_THE_FIRST_COLUMN = 13;
        window.ties = () => [...document.querySelectorAll('#map .ties path')]; window.lit = () => ties().filter(path => path.dataset.condition);
        window.astray = () => {
          const at = document.querySelector('#map .ties').getBoundingClientRect(), boxes = [...document.querySelectorAll('#map [data-node]')].map(node => node.getBoundingClientRect());
          const from = ({ x, y }) => Math.min(...boxes.map(box => { const across = Math.max(box.left - at.left - x, x - box.right + at.left, 0), down = Math.max(box.top - at.top - y, y - box.bottom + at.top, 0); return Math.hypot(across, down); }));
          return Math.max(...ties().map(path => Math.max(from(path.getPointAtLength(0)) - BESIDE_THE_FIRST_COLUMN, from(path.getPointAtLength(path.getTotalLength())))));
        };
        """;

    [Theory]
    [Trait("Verifies", "STATLIB-002")]
    [Trait("Verifies", "STATLIB-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheMapDrawsItsLinesFromWhereItsPartsStandAndNoneOnAPhone(Engine engine)
    {
        await OpenStatusesAsync(engine);
        await ExpectLinesAsync(all: 16, lit: 0);

        await PressAsync("slow");
        await ExpectLinesAsync(all: 19, lit: 4);
        await WidthAsync(750);
        await ExpectLinesAsync(all: 4, lit: 4);

        await WidthAsync(390);
        await ExpectLinesAsync(all: 0, lit: 0);
        var order = await Page.EvaluateAsync<string[]>("[...document.querySelectorAll('#map :is(.takes, .rest, .part)')].sort((a, b) => a.getBoundingClientRect().top - b.getBoundingClientRect().top).map(each => each.querySelector('b')?.textContent ?? each.textContent.trim())");
        Assert.Equal(["The database takes this with it", "Bookings", "Prices", "Members", "Not touched"], order.Take(5));

        await WidthAsync(1280);
        await ExpectLinesAsync(all: 19, lit: 4);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ALineThatLightsUpIsDrawnInAndWithLessMotionNothingMoves(Engine engine)
    {
        await OpenStatusesAsync(engine);
        await Page.EvaluateAsync("window.drawnIn = 0; addEventListener('animationstart', e => { if (e.animationName === 'piu-tie-draws') drawnIn++; }, true)");
        await PressAsync("slow");
        await Page.WaitForFunctionAsync("drawnIn === 4");
        await PressAsync("slow");
        await ExpectLinesAsync(all: 16, lit: 0);

        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await PressAsync("slow");
        await ExpectLinesAsync(all: 19, lit: 4);
        await FramesAsync(3);

        Assert.Equal(0, await Page.EvaluateAsync<int>("[...document.querySelectorAll('#map, #run, #hours, #wall, .piu-daylines')].flatMap(part => part.getAnimations({ subtree: true })).filter(each => each.effect.getComputedTiming().duration > 1).length"));
    }

    [Theory]
    [Trait("Verifies", "STATLIB-006")]
    [InlineData(Engine.Chrome)]
    public async Task TheClockGoesOnWithoutTheServer(Engine engine)
    {
        await OpenStatusesAsync(engine, page => page.Clock.InstallAsync());
        var clock = Page.Locator("#run [role=timer]");
        Line.Hold();
        await StopTheClockAsync();

        await Page.Clock.RunForAsync(1_000);
        var before = await SecondsAsync();
        await Page.Clock.RunForAsync(60_000);
        Assert.Equal(before + 60, await SecondsAsync());
        return;

        async Task<int> SecondsAsync()
        {
            var parts = (await clock.InnerTextAsync()).Split(':').Select(int.Parse).ToArray();
            return parts.Aggregate(0, (sum, part) => sum * 60 + part);
        }
    }

    [Theory]
    [Trait("Verifies", "STATLIB-006")]
    [InlineData(Engine.Chrome)]
    public async Task TheSameLineStopsCountingAndSaysHowItEnded(Engine engine)
    {
        await OpenStatusesAsync(engine);
        await Expect(Page.Locator("#run [role=timer]")).Not.ToHaveTextAsync("");
        await Page.Locator("#run [role=status]").EvaluateAsync("line => { window.line = line; }");

        await PressAsync("crash");

        await Expect(Page.Locator("#run [role=alert]")).ToHaveTextAsync("Crashed 9:57 AM, after 30 s");
        Assert.True(await Page.EvaluateAsync<bool>("window.line === document.querySelector('#run [role=alert]')"));
    }

    [Theory]
    [Trait("Verifies", "STATLIB-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnHourIsPickedInAllOfThemByAPressOrAnArrowKeyAndReadInOneLine(Engine engine)
    {
        await OpenStatusesAsync(engine);
        var (line, slider) = (Page.Locator("#hours .read"), Page.Locator("#hours input"));
        await Expect(line).ToHaveTextAsync("Press an hour to read it.");

        var plot = (await Page.Locator("#hours .plot").First.BoundingBoxAsync())!;
        await Page.Mouse.ClickAsync(plot.X + plot.Width * 3 / 8, plot.Y + 10);
        await ExpectReadAsync(1, "7 to 8 AM 7 timeouts restarted");
        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectReadAsync(2, "8 to 9 AM 8 timeouts restarted");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await ExpectReadAsync(0, "6 to 7 AM 6 timeouts restarted");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowRight");

        await PressAsync("later");
        await ExpectReadAsync(1, "8 to 9 AM 8 timeouts by now restarted");
        return;

        async Task ExpectReadAsync(int at, string words)
        {
            await Expect(line).ToHaveTextAsync(words, new LocatorAssertionsToHaveTextOptions { UseInnerText = true });
            await Expect(slider).ToHaveAttributeAsync("aria-valuetext", string.Join(", ", await Page.Locator("#hours .said > *").AllInnerTextsAsync()));
            Assert.Equal([at, at], await Page.EvaluateAsync<int[]>("[...document.querySelectorAll('#hours [data-on]')].map(bar => [...bar.parentElement.children].indexOf(bar))"));
        }
    }

    [Theory]
    [Trait("Verifies", "STATLIB-008")]
    [InlineData(Engine.Chrome)]
    public async Task ALineThatWasOpenedStaysOpenWithNewFiguresAndInAnotherPlace(Engine engine)
    {
        await OpenStatusesAsync(engine);
        var (token, printer) = (Page.Locator("#token details"), Page.Locator("#printer details"));
        await token.Locator("summary").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(token).ToHaveAttributeAsync("open", "");

        await RedrawAsync();
        await PressAsync("turn");

        await Expect(Page.Locator(".piu-dayline").First).ToHaveAttributeAsync("id", "token");
        await Expect(token.Locator("i").Nth(12)).ToHaveAttributeAsync("style", "--all:0.25;--failed:0");
        await Expect(token).ToHaveAttributeAsync("open", "");
        await Expect(printer).Not.ToHaveAttributeAsync("open", "");
    }

    [Theory]
    [Trait("Verifies", "STATLIB-004")]
    [InlineData(Engine.Chrome)]
    public async Task TheWallFitsEveryWidthWithAllItsDays(Engine engine)
    {
        await OpenStatusesAsync(engine);
        foreach (var width in new[] { 1280, 750, 390, 320 })
        {
            await WidthAsync(width);
            var (least, over) = (await Page.EvaluateAsync<double>("Math.min(...[...document.querySelectorAll('#wall li .days i')].map(day => day.getBoundingClientRect().width))"), await Page.EvaluateAsync<int>("document.documentElement.scrollWidth - innerWidth"));

            Assert.True(least >= 1 && over <= 0, $"at {width} pixels a day is {least:0.0} wide, and the page {over} too wide");
        }
    }

    private async Task OpenStatusesAsync(Engine engine, Func<IPage, Task>? before = null)
    {
        await OpenAsync("LiveStatuses", engine, before: async page =>
        {
            await page.AddInitScriptAsync(WhereTheLinesAre);
            if (before != null) await before(page);
        });
    }

    private async Task WidthAsync(int width)
    {
        await Page.SetViewportSizeAsync(width, 800);
        await FramesAsync(3);
    }

    private async Task ExpectLinesAsync(int all, int lit)
    {
        await Page.WaitForFunctionAsync("([all, many]) => ties().length === all && lit().length === many", new[] { all, lit });
        await FramesAsync(3);
        if (all > 0) Assert.InRange(await Page.EvaluateAsync<double>("astray()"), 0, AHair);
    }
}
