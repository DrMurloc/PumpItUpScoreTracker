using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

[Collection("Storybook")]
public sealed class ChartListTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string AtTheTop = "() => { const at = [...document.querySelectorAll('#all [data-chart]')].map(chart => ({ chart: chart.dataset.chart, top: chart.getBoundingClientRect().top })).filter(each => each.top > 47).sort((a, b) => a.top - b.top); return at[0].chart; }";

    [Theory]
    [Trait("Verifies", "GAMELIB-006")]
    [InlineData(Engine.Chrome, false, 0)]
    [InlineData(Engine.Safari, false, 0)]
    [InlineData(Engine.Chrome, true, 0)]
    [InlineData(Engine.Safari, true, 0)]
    [InlineData(Engine.Chrome, false, 700)]
    [InlineData(Engine.Safari, true, 700)]
    public async Task AnotherLookKeepsTheChartAtTheTopWhereItWas(Engine engine, bool phone, int late)
    {
        await OpenAsync("LiveCharts", engine, phone, page => late == 0 ? Task.CompletedTask : page.RouteAsync("**/*.png", async route =>
        {
            await Task.Delay(late);
            await route.ContinueAsync();
        }));
        await Page.EvaluateAsync("document.querySelectorAll('#all [data-chart]')[19].scrollIntoView({ block: 'start', behavior: 'instant' }); scrollBy({ top: -60, behavior: 'instant' })");
        await FramesAsync(3);
        var chart = await Page.EvaluateAsync<string>(AtTheTop);

        foreach (var look in new[] { "Compact", "Table", "Comfortable" })
        {
            var was = await TopOfAsync(chart);
            await PressWhereItStandsAsync(look, phone);
            await Expect(Page.Locator($"#all .piu-chartlist[data-density={look.ToLowerInvariant()}]")).ToHaveCountAsync(1);
            await Page.WaitForTimeoutAsync(late + 300);

            Assert.InRange(Math.Abs(await TopOfAsync(chart) - was), 0, 2);
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheFiveBordersDifferInShapeAndNotOnlyInColor(Engine engine)
    {
        await OpenAsync("LiveCharts", engine);

        var shapes = await Page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('#five .piu-tile')].map(tile => {
              const line = getComputedStyle(tile), shadow = line.boxShadow.replace(/(rgb|color|oklab|oklch)[^)]*\)/g, ''), around = getComputedStyle(tile, '::after');
              return [line.borderTopStyle, line.borderTopWidth, shadow, line.outlineStyle, line.outlineWidth, around.borderTopStyle, around.borderTopWidth, around.boxShadow.replace(/(rgb|color|oklab|oklch)[^)]*\)/g, '')].join(' ');
            })
            """);

        Assert.Equal(5, shapes.Distinct().Count());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task SixBadgesAreAllOnACardAsNarrowAsItGets(Engine engine)
    {
        await OpenAsync("LiveCharts", engine, true);
        await Box("badges").ScrollIntoViewIfNeededAsync();
        await FramesAsync(3);

        var hidden = await Page.EvaluateAsync<string[]>("""
            () => { const card = document.querySelector('#badges .piu-chart').getBoundingClientRect(), all = [...document.querySelectorAll('#badges .piu-skill')];
              return all.length === 6 ? all.filter(badge => { const at = badge.getBoundingClientRect(); return !badge.checkVisibility() || at.right > card.right || at.bottom > card.bottom || at.width < 8; }).map(badge => badge.textContent) : [`${all.length} badges`]; }
            """);

        Assert.Empty(hidden);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATierThatTakesAnothersPlaceIsNotFoldedBecauseThatOneWas(Engine engine)
    {
        await OpenAsync("LiveCharts", engine);
        await Box("tiers").Locator("summary").First.ClickAsync();
        await Expect(Box("tiers").Locator("details:not([open])")).ToHaveCountAsync(1);

        await PressAsync("Gone");

        await Expect(Box("tiers").Locator("details")).ToHaveCountAsync(1);
        await Expect(Box("tiers").Locator("details[open]")).ToContainTextAsync("Solid");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AColumnWithoutRoomIsNamedAndTheTicksAreKept(Engine engine)
    {
        await OpenAsync("LiveCharts", engine);
        await PressAsync("Table");
        await Expect(Page.Locator("#all .heads > [data-column=Artist]")).ToBeVisibleAsync();
        await Page.Locator(".piu-columnpicker button").First.ClickAsync();
        await Page.GetByLabel("BPM").UncheckAsync();
        await Expect(Page.Locator("#all .heads > [data-column=BPM]")).ToHaveCountAsync(0);

        await Page.SetViewportSizeAsync(700, 800);
        await Expect(Page.Locator(".piu-columnpicker [data-says]")).ToHaveTextAsync("No room here for Artist.");

        await Page.ReloadAsync();
        await PressAsync("Table");
        await Expect(Page.Locator("#all .piu-chartrow").First).ToBeVisibleAsync();
        await Expect(Page.Locator("#all .heads > [data-column=BPM]")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-009")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressOnYourScoreInALongListOpensItsBox(Engine engine)
    {
        await OpenAsync("LiveCharts", engine);

        await Page.Locator("#all .piu-score").Nth(1).ClickAsync();

        await Expect(Page.Locator(".piu-pop:popover-open .where")).ToHaveTextAsync("#11 of 94 peers");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectFocusAsync("SS");
    }

    private async Task PressWhereItStandsAsync(string id, bool phone)
    {
        var at = (await Box(id).BoundingBoxAsync())!;
        var (x, y) = (at.X + at.Width / 2, at.Y + at.Height / 2);
        await (phone ? Page.Touchscreen.TapAsync(x, y) : Page.Mouse.ClickAsync(x, y));
    }

    private Task<double> TopOfAsync(string chart) => Page.EvaluateAsync<double>("chart => document.querySelector(`#all [data-chart='${chart}']`).getBoundingClientRect().top", chart);
}
