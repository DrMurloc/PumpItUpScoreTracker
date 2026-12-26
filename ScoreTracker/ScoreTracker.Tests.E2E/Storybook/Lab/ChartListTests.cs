using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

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
        await GoToAsync(19);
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
    [Trait("Verifies", "GAMELIB-006")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, false)]
    public async Task ItKeepsTheChartYouAreAtNowAndNotTheOneOfAPressBefore(Engine engine, bool phone)
    {
        await OpenAsync("LiveCharts", engine, phone);
        await GoToAsync(12);
        await Page.Locator("#all .piu-todo").Nth(14).ClickAsync();
        await Expect(Page.Locator("#all .piu-todo[aria-pressed=true]")).ToHaveCountAsync(1);

        await GoToAsync(33);
        var chart = await Page.EvaluateAsync<string>(AtTheTop);
        var was = await TopOfAsync(chart);
        await LookAtItAsAsync("Table", phone);
        Assert.InRange(Math.Abs(await TopOfAsync(chart) - was), 0, 2);

        await Page.EvaluateAsync("scrollTo({ top: 0, behavior: 'instant' })");
        await FramesAsync(3);
        await LookAtItAsAsync("Comfortable", phone);
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ScrolledOnBeforeTheAnswerItKeepsTheChartYouGotTo(Engine engine)
    {
        await OpenAsync("LiveCharts", engine);
        await GoToAsync(5);
        Line.Hold();
        await PressWhereItStandsAsync("Compact", false);
        await Page.EvaluateAsync("scrollBy({ top: 780, behavior: 'instant' })");
        await FramesAsync(3);
        var chart = await Page.EvaluateAsync<string>(AtTheTop);
        var was = await TopOfAsync(chart);

        Line.LetGo();
        await Expect(Page.Locator("#all .piu-chartlist")).ToHaveAttributeAsync("data-density", "compact");
        await FramesAsync(3);

        Assert.InRange(Math.Abs(await TopOfAsync(chart) - was), 0, 2);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThePickedLookIsThereAgainOnTheNextVisit(Engine engine)
    {
        await OpenAsync("LiveCharts", engine);
        await LookAtItAsAsync("Compact", false);

        await Page.ReloadAsync();

        await Expect(Page.Locator("#all .piu-chartlist")).ToHaveAttributeAsync("data-density", "compact");
        await Expect(Look("Compact")).ToBeCheckedAsync();
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AChartThatIsInTwoWeeksStaysTheOneOfItsWeek(Engine engine)
    {
        await OpenAsync("LiveCharts?weeks=1", engine, true);
        await GoToAsync(34);
        var chart = await Page.EvaluateAsync<string>(AtTheTop);
        var was = await TopOfAsync(chart, 1);

        await LookAtItAsAsync("Table", true);

        Assert.InRange(was, 47, 200);
        Assert.InRange(Math.Abs(await TopOfAsync(chart, 1) - was), 0, 2);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-006")]
    [InlineData(Engine.Chrome, 900)]
    [InlineData(Engine.Safari, 900)]
    [InlineData(Engine.Chrome, 40)]
    [InlineData(Engine.Safari, 40)]
    public async Task InAPaneThatScrollsItKeepsTheChartToo(Engine engine, int down)
    {
        const string first = "() => { const pane = document.querySelector('#all').getBoundingClientRect().top; return [...document.querySelectorAll('#all [data-chart]')].find(chart => chart.getBoundingClientRect().top > pane - 2).dataset.chart; }";
        await OpenAsync("LiveCharts?pane=1", engine);
        await Page.EvaluateAsync("down => document.querySelector('#all').scrollTop = down", down);
        await FramesAsync(3);
        var chart = await Page.EvaluateAsync<string>(first);
        var was = await TopOfAsync(chart);

        await LookAtItAsAsync("Table", false);

        Assert.InRange(was, 440, 700);
        Assert.InRange(Math.Abs(await TopOfAsync(chart) - was), 0, 2);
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
        await Look("Table").ClickAsync();
        await Expect(Page.Locator("#all .heads > [data-column=Artist]")).ToBeVisibleAsync();
        await Page.Locator(".piu-columnpicker button").First.ClickAsync();
        await Page.GetByLabel("BPM").UncheckAsync();
        await Expect(Page.Locator("#all .heads > [data-column=BPM]")).ToHaveCountAsync(0);

        await Page.SetViewportSizeAsync(700, 800);
        await Expect(Page.Locator(".piu-columnpicker [data-says]")).ToHaveTextAsync("No room here for Artist.");

        await Page.ReloadAsync();
        await Expect(Page.Locator("#all .piu-chartrow").First).ToBeVisibleAsync();
        await Expect(Page.Locator("#all .heads > [data-column=BPM]")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-009")]
    [InlineData("LiveCharts", Engine.Chrome)]
    [InlineData("LiveCharts", Engine.Safari)]
    [InlineData("Charts", Engine.Chrome)]
    [InlineData("Charts", Engine.Safari)]
    public async Task APressOnYourScoreInALongListOpensItsBox(string what, Engine engine)
    {
        await OpenAsync(what, engine);

        await Page.Locator("#all .piu-score").Nth(1).ClickAsync();

        await Expect(Page.Locator(".piu-pop:popover-open .where")).ToHaveTextAsync("#11 of 94 peers");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectFocusAsync("SS");
    }

    private async Task GoToAsync(int at)
    {
        await Page.EvaluateAsync("at => { document.querySelectorAll('#all [data-chart]')[at].scrollIntoView({ block: 'start', behavior: 'instant' }); scrollBy({ top: -60, behavior: 'instant' }); }", at);
        await FramesAsync(3);
    }

    private async Task LookAtItAsAsync(string look, bool phone)
    {
        await PressWhereItStandsAsync(look, phone);
        await Expect(Page.Locator("#all .piu-chartlist")).ToHaveAttributeAsync("data-density", look.ToLowerInvariant());
        await FramesAsync(3);
    }

    private ILocator Look(string look) => Page.GetByRole(AriaRole.Radio, new PageGetByRoleOptions { Name = look, Exact = true });

    private async Task PressWhereItStandsAsync(string look, bool phone)
    {
        var at = (await Look(look).BoundingBoxAsync())!;
        var (x, y) = (at.X + at.Width / 2, at.Y + at.Height / 2);
        await (phone ? Page.Touchscreen.TapAsync(x, y) : Page.Mouse.ClickAsync(x, y));
    }

    private Task<double> TopOfAsync(string chart, int nth = 0) =>
        Page.EvaluateAsync<double>("([chart, nth]) => document.querySelectorAll(`#all [data-chart='${chart}']`)[+nth].getBoundingClientRect().top", new[] { chart, $"{nth}" });
}
