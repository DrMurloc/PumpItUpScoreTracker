using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class NestTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData("outer", "press", Engine.Chrome)]
    [InlineData("outer", "press", Engine.Safari)]
    [InlineData("box", "code", Engine.Chrome)]
    [InlineData("box", "code", Engine.Safari)]
    [InlineData("menu", "press", Engine.Chrome)]
    [InlineData("menu", "press", Engine.Safari)]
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
    public async Task OneThatIsAskedForAgainBeforeABusyBrowserHasSaidItClosedStillOpens(Engine engine)
    {
        await OpenAsync("Live", engine, before: page => page.Clock.InstallAsync());
        await PressAsync("box");
        await PressAsync("boxed-by-code");
        await ExpectOpenAsync("boxed-code");
        await ExpectStepAsync();
        await StopTheClockAsync();

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("boxed-code");
        await PressAsync("boxed-by-code");
        await UntilThePageHasHeardAsync();
        await Page.Clock.RunForAsync(3_000);

        await ExpectOpenAsync("boxed-code");
    }

    [Fact]
    [Trait("Verifies", "LIB-006")]
    public async Task OneThatComesInTheVeryMomentTheLastClosingHasEndedStays()
    {
        await OpenAsync("Live", Engine.Chrome);
        await PressAsync("menu");
        await PressAsync("rowed-by-code");
        await ExpectOpenAsync("rowed-code");
        await StillAsync(Box("rowed-code"));

        Assert.Equal("open", await Page.EvaluateAsync<string>("""
            async () => {
              const dialog = document.getElementById('rowed-code'), menu = dialog.closest('.piu-menu'), frame = () => new Promise(requestAnimationFrame);
              if (!dialog.matches(':modal')) return 'shut before anybody closed it';
              dialog.close(); while (menu.matches(':popover-open')) await frame();
              await Promise.allSettled(menu.getAnimations().map(fade => fade.finished));
              dialog.dataset.wish = 'open in that moment'; for (let frames = 0; frames < 5; frames++) await frame();
              await new Promise(done => setTimeout(done)); return dialog.matches(':modal') ? 'open' : 'shut again';
            }
            """).WaitAsync(LongerThanItEverTakes));
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    public async Task OneThatComesAfterTheReaderHasLeftHoldsNothing(Engine engine)
    {
        await OpenAsync("Live", engine);
        await OpenDialogAsync("outer");
        Line.Hold();
        await PressAsync("deep-by-code");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("outer");
        await StillAsync(Box("outer"));
        Line.LetGo();

        await Expect(Box("deep-code")).ToHaveAttributeAsync("data-wish", "open 1");
        await ExpectClosedAsync("deep-code");
        await ExpectThePageAnswersAsync();

        await OpenDialogAsync("outer");
        await PressAsync("deep-by-code");
        await ExpectOpenAsync("deep-code");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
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

        await TurnAsync("altale");

        await ExpectOpenAsync("row-odin");
        await Page.Keyboard.TypeAsync(" a word");
        await Expect(Box("type-odin")).ToHaveValueAsync("half a word");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("row-odin");

        await TurnAsync("odin");
        await FramesAsync(10);
        await ExpectClosedAsync("row-odin");
        await ExpectThePageAnswersAsync();
    }

    private async Task TurnAsync(string first)
    {
        await Page.EvaluateAsync("document.querySelector('#turn').click()");
        await Page.WaitForFunctionAsync("first => document.querySelector('[id^=load-]').id === `load-${first}`", first);
    }
}
