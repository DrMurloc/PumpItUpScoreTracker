using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ChartDetailsScriptTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [Trait("Verifies", "DETAILS-001")]
    [InlineData(Engine.Chrome, true, "100% in 0.42s")]
    [InlineData(Engine.Chrome, false, "32px in 0.42s")]
    [InlineData(Engine.Safari, true, "100% in 0.42s")]
    public async Task ItSlidesInFromBelowThePhoneAndComesUpALittleOnAWiderScreen(Engine engine, bool isPhone, string comes)
    {
        await OpenAsync("LiveFirstWordsInDetails", engine, isPhone);
        await Page.EvaluateAsync("() => { chart.style.transitionDuration = '1000s'; }");

        await PressAsync("open-chart");
        await ExpectOpenAsync("chart");

        Assert.Equal(comes, await Page.EvaluateAsync<string>("""
            () => {
              const from = chart.getAnimations().find(each => each.transitionProperty === 'translate').effect.getKeyframes()[0].translate.split(' ')[1];
              chart.style.transitionDuration = '';
              const { transitionProperty, transitionDuration } = getComputedStyle(chart);
              return `${from} in ${transitionDuration.split(', ')[transitionProperty.split(', ').indexOf('translate')]}`;
            }
            """));
        Assert.Equal("0px", await Page.EvaluateAsync<string>("() => { chart.getAnimations().forEach(each => each.finish()); return getComputedStyle(chart).translate.replace('none', '0px'); }"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-001")]
    public async Task ForAReaderWhoAskedForLessMotionItStandsThereAtOnce()
    {
        await OpenAsync("LiveFirstWordsInDetails", Engine.Chrome, phone: true, page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

        await OpenDialogAsync("chart");

        Assert.True(await Page.EvaluateAsync<bool>("Math.max(...getComputedStyle(chart).transitionDuration.split(',').map(parseFloat)) < .001"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-017")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    public async Task AChartSteppedIntoBeginsAtItsTopAndTheWayBackIsWhereTheReaderWasOnTheSameRow(Engine engine, bool isPhone)
    {
        await OpenAsync("ChartBeside", engine, isPhone);
        await OpenDialogAsync("chart");
        await Box("kugutsu").ScrollIntoViewIfNeededAsync();
        var top = await CallAsync<double>("topOf(about)");
        Assert.True(top > 500);

        await CallAsync<object>("landAt(about, 0, null)");
        await ExpectFocusAsync("chart-t");
        Assert.True(await Page.EvaluateAsync<bool>("[...document.querySelectorAll('#chart > .body, #chart .column')].every(pane => pane.scrollTop === 0)"));

        await CallAsync<object>($"landAt(about, {FormattableString.Invariant($"{top}")}, 'kugutsu')");
        await ExpectFocusAsync("kugutsu");
        Assert.Equal(top, await CallAsync<double>("topOf(about)"));

        await CallAsync<object>("landAt(about, 0, 'a chart that is not among them')");
        await ExpectFocusAsync("chart-t");
    }

    [Theory]
    [Trait("Verifies", "DETAILS-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneAReaderAtTheTabsStaysThereWithEveryNextChartAndNeverSeesItSomewhereElse(Engine engine)
    {
        await OpenWalksAsync(engine);
        await Page.EvaluateAsync("""
            () => {
              const body = document.querySelector('#chart > .body'); window.whereTheTabsAre = () => Math.round(document.querySelector('.cd-about').getBoundingClientRect().top - body.getBoundingClientRect().top);
              body.scrollTop += whereTheTabsAre(); document.getElementById('stats').focus({ preventScroll: true });
              window.seen = new Set(); const look = () => { seen.add(whereTheTabsAre()); requestAnimationFrame(look); }; look();
            }
            """);

        for (var i = 0; i < 3; i++) await Page.Keyboard.PressAsync("j");
        await ExpectTheChartAsync("Paradoxx");
        Assert.Equal(new[] { 0 }, await Page.EvaluateAsync<int[]>("[...seen]"));
        await Expect(Box("stats")).ToBeFocusedAsync();

        await Page.Locator(".cd-lead").EvaluateAsync("lead => { lead.style.height = '1300px'; }");
        await FramesAsync(5);
        Assert.Equal(0, await Page.EvaluateAsync<int>("whereTheTabsAre()"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task FromAnywhereAboveTheTabsTheNextChartBeginsAtItsTopAndTheFocusStaysOnTheButtonsUntilTheListEnds(Engine engine)
    {
        await OpenWalksAsync(engine);
        await Page.EvaluateAsync("document.querySelector('#chart > .body').scrollTop = 200");
        var next = Page.Locator(".piu-walk[data-way=next]");
        await next.FocusAsync();

        await next.ClickAsync();
        await ExpectTheChartAsync("Altale");
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.querySelector('#chart > .body').scrollTop"));
        await Expect(next).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Enter");
        await ExpectTheChartAsync("INFINITY");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectTheChartAsync("Paradoxx");
        await Expect(next).ToBeDisabledAsync();
        await Expect(Page.Locator(".piu-walk[data-way=previous]")).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task JAndKLeadOnOnlyWhenNothingIsTypedNoMenuIsOpenNoOtherKeyIsHeldAndNoQuestionStandsThere()
    {
        await OpenWalksAsync(Engine.Chrome);
        await Page.EvaluateAsync("document.body.dispatchEvent(new Event('keydown', { bubbles: true }))");
        foreach (var keys in new[] { "Control+j", "Alt+j", "Meta+j", "k" }) await Page.Keyboard.PressAsync(keys);
        await Button("More").ClickAsync();
        await Page.Keyboard.PressAsync("j");
        await Page.Keyboard.PressAsync("Escape");
        await Box("comment").Locator("input").FillAsync("a j");
        await Page.Keyboard.PressAsync("j");
        await Page.Locator("#chart .head .piu-h2").FocusAsync();
        await Page.Keyboard.PressAsync("j");
        await Expect(Button("Keep editing")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("j");
        await Button("Keep editing").ClickAsync();
        await RedrawAsync();
        await ExpectTheChartAsync("Odin");
        await Expect(Box("comment").Locator("input")).ToHaveValueAsync("a jj");

        await Page.Locator("#chart .head .piu-h2").FocusAsync();
        await Page.Keyboard.PressAsync("j");
        await Button("Discard").ClickAsync();
        await ExpectTheChartAsync("Altale");
        await Page.Keyboard.PressAsync("k");
        await ExpectTheChartAsync("Odin");
    }

    [Theory]
    [Trait("Verifies", "CHARTKIT-006")]
    [InlineData(Engine.Chrome, "[data-reply]", ".piu-comment > form")]
    [InlineData(Engine.Safari, "[data-reply]", ".piu-comment > form")]
    [InlineData(Engine.Chrome, "button.piu-commentbox", ".room form")]
    [InlineData(Engine.Safari, "button.piu-commentbox", ".room form")]
    public async Task TheBoxTheRulesLeadToStandsWholeUnderThePinnedTabs(Engine engine, string opens, string box)
    {
        await OpenAsync("LiveFirstWordsInDetails", engine, phone: true);
        await OpenDialogAsync("chart");
        await Page.Locator(opens).First.ClickAsync();
        await ExpectUnderTheTabsAsync(".piu-commentrules > .title");
        foreach (var tick in new[] { 0, 1 }) await Page.Locator(".piu-commentrules input").Nth(tick).CheckAsync();

        await Button("Continue").ClickAsync();

        await Expect(Page.Locator($"{box} textarea")).ToBeFocusedAsync();
        await ExpectUnderTheTabsAsync(box);
    }

    [Theory]
    [Trait("Verifies", "STEPCMT-011")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BesideTheStepsTheRulesScrollInTheirPanelAlsoWhileItsMenuIsOpen(bool isPhone)
    {
        await OpenAsync("StepsRules", Engine.Chrome, isPhone);

        var (room, panel) = (await Page.Locator(".room").BoundingBoxAsync(), await Page.Locator(".sc-panel").BoundingBoxAsync());

        Assert.True(room!.Y + room.Height <= panel!.Y + panel.Height);
        await Button("Continue").ScrollIntoViewIfNeededAsync();
        await Expect(Button("Continue")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
    }

    private async Task OpenWalksAsync(Engine engine)
    {
        await OpenAsync("LiveWalks", engine, phone: true);
        await Page.EvaluateAsync("async () => { await import('/js/chart-details.js'); }");
        await OpenDialogAsync("chart");
    }

    private Task ExpectUnderTheTabsAsync(string what) => Page.WaitForFunctionAsync("what => { const under = document.querySelector(what)?.getBoundingClientRect().top - document.querySelector('.piu-tabs').getBoundingClientRect().bottom; return under >= 0 && under < 300; }", what, new PageWaitForFunctionOptions { Timeout = 10_000 });

    private Task ExpectTheChartAsync(string song) => Expect(Page.Locator("#chart .titles > .piu-h2")).ToHaveTextAsync(song);

    private Task<T> CallAsync<T>(string what) => Page.EvaluateAsync<T>($"async () => {{ const about = document.querySelector('.cd-about'); return (await import('/js/chart-details.js')).{what}; }}");
}
