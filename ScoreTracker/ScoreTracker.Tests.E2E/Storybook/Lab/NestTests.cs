using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class NestTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string WritesDownWhatHappens = """
        {
          const start = performance.now(), happened = [], say = what => happened.push(`${Math.round(performance.now() - start)} ${what}`);
          for (const type of ['click', 'openchanged']) addEventListener(type, e => say(`${type} on ${e.target.id || e.target.closest('[id]')?.id} ${e.detail?.open ?? ''}`), true);
          new MutationObserver(all => all.forEach(({ target, attributeName }) => { if (target.matches('dialog')) say(`${target.id}: ${attributeName} is ${attributeName === 'open' ? target.open : target.dataset.wish}`); }))
            .observe(document, { subtree: true, attributes: true, attributeFilter: ['open', 'data-wish'] });
          window.howItStands = id => {
            const d = document.getElementById(id);
            return `${id}: wish ${d.dataset.wish}, open ${d.open}, modal ${d.matches(':modal')}, seen ${d.checkVisibility()}; tick ${document.querySelector('#ticks').textContent}; ${JSON.stringify(history.state)}; ${happened.join(' | ')}`;
          };
        }
        """;

    public static TheoryData<string, string, Engine> Nests()
    {
        var all = new TheoryData<string, string, Engine>();
        foreach (var place in new[] { "outer", "box", "menu" })
        foreach (var how in new[] { "press", "code" })
        foreach (var engine in Enum.GetValues<Engine>())
            all.Add(place, how, engine);
        return all;
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [MemberData(nameof(Nests))]
    public async Task OneOpensOnTopOfTheDialogTheBoxOrTheMenuItStandsIn(string place, string how, Engine engine)
    {
        var (name, around) = place switch
        {
            "outer" => ("deep", "#outer:modal"), "box" => ("boxed", ".piu-pop:popover-open"), _ => ("rowed", ".piu-menu:popover-open")
        };
        await OpenAsync("Live", engine, before: page => page.AddInitScriptAsync(WritesDownWhatHappens));

        foreach (var (way, go) in WaysOut.Where(way => way.Name != "its own button"))
        {
            if (await Page.Locator(around).CountAsync() == 0) await PressAsync(place == "outer" ? "open-outer" : place);
            await PressAsync($"{name}-by-{how}");
            await ExpectItCameAsync($"{name}-{how}", $"{name}-by-{how}", way);
            await ExpectStepAsync();
            await StillAsync(Box($"{name}-{how}"));

            await go($"{name}-{how}");

            await ExpectClosedAsync($"{name}-{how}");
            await Expect(Page.Locator(around)).ToHaveCountAsync(place == "menu" ? 0 : 1);
        }

        if (place != "menu") await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator(around)).ToHaveCountAsync(0);
        await ExpectThePageAnswersAsync();
    }

    private async Task ExpectItCameAsync(string id, string button, string round)
    {
        try
        {
            await ExpectOpenAsync(id);
        }
        catch (PlaywrightException)
        {
            var before = await Page.EvaluateAsync<string>("howItStands", id);
            await PressAsync(button);
            await Task.Delay(3000);
            Assert.Fail($"It never came in the round of {round}. {before}\nPressed once more. {await Page.EvaluateAsync<string>("howItStands", id)}");
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneThatIsAskedForAgainBeforeABusyBrowserHasSaidItClosedStillOpens(Engine engine)
    {
        await OpenAsync("Live", engine);
        await PressAsync("box");
        await PressAsync("boxed-by-code");
        await ExpectOpenAsync("boxed-code");
        await ExpectStepAsync();
        await Page.EvaluateAsync("() => { const later = window.setTimeout; window.setTimeout = (does, ms, ...given) => later(does, Math.max(ms ?? 0, 3000), ...given); }");

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("boxed-code");
        await PressAsync("boxed-by-code");

        await ExpectOpenAsync("boxed-code");
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneThatComesAfterTheReaderHasLeftHoldsNothing(Engine engine)
    {
        await OpenAsync("Live", engine);
        await OpenDialogAsync("outer");
        Line.EachWay = TimeSpan.FromSeconds(1);
        await PressAsync("deep-by-code");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("outer");

        await Expect(Box("deep-code")).ToHaveAttributeAsync("data-wish", "open 1");
        await ExpectClosedAsync("deep-code");
        await ExpectThePageAnswersAsync();

        await OpenDialogAsync("outer");
        await PressAsync("deep-by-code");
        await ExpectOpenAsync("deep-code");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADialogThatLeadsElsewhereMakesWayWithWhatStandsInIt(Engine engine)
    {
        await OpenAsync("Live", engine);
        await OpenDialogAsync("outer");
        await PressAsync("deep-by-press");
        await ExpectOpenAsync("deep-press");

        await Page.EvaluateAsync("document.querySelector('#load').click()");

        await ExpectOpenAsync("loaded");
        await ExpectClosedAsync("deep-press");
        await ExpectClosedAsync("outer");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("loaded");
        await ExpectThePageAnswersAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneInARowThatMovesStaysOpenAndKeepsTheTyping(Engine engine)
    {
        await OpenAsync("Live", engine);
        await PressAsync("load-odin");
        await ExpectOpenAsync("row-odin");
        await PressAsync("type-odin");
        await Page.Keyboard.TypeAsync("half");

        await TurnAsync();

        await ExpectOpenAsync("row-odin");
        await Page.Keyboard.TypeAsync(" a word");
        await Expect(Box("type-odin")).ToHaveValueAsync("half a word");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("row-odin");
        await ExpectThePageAnswersAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneTheReaderClosedStaysClosedWhenItsRowMoves(Engine engine)
    {
        await OpenAsync("Live", engine);
        await PressAsync("load-odin");
        await ExpectOpenAsync("row-odin");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("row-odin");

        await TurnAsync();

        await FramesAsync(10);
        await ExpectClosedAsync("row-odin");
        await ExpectThePageAnswersAsync();
    }

    private async Task TurnAsync()
    {
        await Page.EvaluateAsync("document.querySelector('#turn').click()");
        await Page.WaitForFunctionAsync("document.querySelector('[id^=load-]').id === 'load-altale'");
    }
}
