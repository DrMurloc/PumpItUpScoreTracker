using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class NestTests(StorybookFixture storybook) : LabTest(storybook)
{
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
        await OpenAsync("Live", engine);

        foreach (var (_, go) in WaysOut.Where(way => way.Name != "its own button"))
        {
            if (await Page.Locator(around).CountAsync() == 0) await PressAsync(place == "outer" ? "open-outer" : place);
            await PressAsync($"{name}-by-{how}");
            await ExpectOpenAsync($"{name}-{how}");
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
    [InlineData("open-outer", "deep")]
    [InlineData("menu", "rowed")]
    public async Task OneThatComesInTheVeryMomentTheLastClosingHasEndedStays(string opener, string name)
    {
        await OpenAsync("Live", Engine.Chrome);
        await PressAsync(opener);
        await PressAsync($"{name}-by-code");
        await ExpectOpenAsync($"{name}-code");
        await StillAsync(Box($"{name}-code"));

        Assert.Equal("open", await Page.EvaluateAsync<string>("""
            async id => {
              const dialog = document.getElementById(id), last = dialog.closest('.piu-menu') ?? dialog, frame = () => new Promise(requestAnimationFrame);
              if (!dialog.matches(':modal')) return 'shut before anybody closed it';
              dialog.close(); while (last.matches(':modal, :popover-open')) await frame();
              await Promise.allSettled(last.getAnimations().map(fade => fade.finished));
              dialog.dataset.wish = 'open in that moment'; for (let frames = 0; frames < 5; frames++) await frame();
              await new Promise(done => setTimeout(done)); return dialog.matches(':modal') ? 'open' : 'shut again';
            }
            """, $"{name}-code").WaitAsync(LongerThanItEverTakes));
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
