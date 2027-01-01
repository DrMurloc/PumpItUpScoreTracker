using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class StepTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string AfterTheSoftLoad = "Blazor.addEventListener('enhancedload', () => requestAnimationFrame(() => requestAnimationFrame(done)));";

    [Theory]
    [InlineData("leave", Engine.Chrome)]
    [InlineData("leave-later", Engine.Safari)]
    public async Task AHandlerThatClosesItsDialogAndLeavesThePageGetsThere(string button, Engine engine)
    {
        await OpenAsync("Live", engine);
        await OpenLoadedAsync();
        await Page.EvaluateAsync("window.before = true");

        await PressAsync("again");
        await Page.WaitForFunctionAsync("window.before === undefined && document.querySelector('#redraws')");
        await UntilItStandsAsync();
        await ExpectClosedAsync("loaded");

        await OpenLoadedAsync();
        await PressAsync(button);

        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Rows");
        await Expect(Button("Open paradoxx")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAddressWrittenRightAfterClosingStays(Engine engine)
    {
        await OpenAsync("Plain", engine);
        foreach (var when in new[] { "before", "after" })
        {
            await OpenDialogAsync("side");
            await ExpectStepAsync();

            await Page.EvaluateAsync("""
                async when => {
                  const settles = () => new Promise(done => setTimeout(() => setTimeout(done))); document.querySelector('#side').close();
                  if (when === 'after') await settles(); history.pushState(null, '', `/Lab/Plain?written=${when}`); await settles();
                }
                """, when).WaitAsync(LongerThanItEverTakes);
            await FramesAsync(20);
            Assert.Equal($"?written={when}", await Page.EvaluateAsync<string>("location.search"));
        }

        Assert.Empty(Asked);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAddressOfItsOwnGoesWithTheDialog(Engine engine)
    {
        await OpenAsync("Plain?chart=altale", engine, before: FromAnotherPageAsync);
        await Page.EvaluateAsync("history.replaceState(history.state, '', '/Lab/Plain')");
        foreach (var (way, go) in WaysOut)
        {
            await OpenDialogAsync("words");
            await ExpectStepAsync();
            await Page.EvaluateAsync("history.replaceState(history.state, '', '/Lab/Plain?chart=odin')");

            await go("words");
            await ExpectClosedAsync("words");

            await FramesAsync(5);
            Assert.Equal($"{way}: /Lab/Plain", $"{way}: {await Page.EvaluateAsync<string>("location.pathname + location.search")}");
        }

        Assert.Empty(Asked);
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThePageStaysWhereItWasScrolledToWhileOneWasOpen(Engine engine)
    {
        await OpenAsync("Live", engine);
        foreach (var (way, go) in WaysOut.Where(way => way.Name != "its own button"))
        {
            await Page.EvaluateAsync("scrollTo(0, 100)");
            await OpenDialogAsync("side");
            await ExpectStepAsync();
            await Page.Mouse.MoveAsync(300, 400);
            await Page.Mouse.WheelAsync(0, 1200);
            await Page.WaitForFunctionAsync("scrollY > 1000");
            await FramesAsync(20);
            var at = await ScrolledAsync();

            await go("side");
            await ExpectClosedAsync("side");
            await FramesAsync(10);

            Assert.Equal($"{way}: {at}", $"{way}: {await ScrolledAsync()}");
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData("Blazor.navigateTo(location.href, { replaceHistoryEntry: true, forceLoad: false })", Engine.Chrome)]
    [InlineData("history.pushState(null, '', '/Lab/Plain?type=d'); history.back()", Engine.Chrome)]
    public async Task OneStaysOpenWhenItsPageIsLoadedSoftly(string load, Engine engine)
    {
        await OpenAsync("Plain", engine);
        await OpenDialogAsync("side");
        await ExpectStepAsync();

        await Page.EvaluateAsync($"() => new Promise(done => {{ {AfterTheSoftLoad} {load}; }})").WaitAsync(LongerThanItEverTakes);

        await ExpectOpenAsync("side");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("side");
        await ExpectThePageAnswersAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ASoftLoadOfAnotherPageTakesItAway(Engine engine)
    {
        await OpenAsync("Plain", engine);
        await OpenDialogAsync("words");
        await ExpectStepAsync();

        await Page.EvaluateAsync($"() => new Promise(done => {{ {AfterTheSoftLoad} Blazor.navigateTo('/Lab/Twin', {{ replaceHistoryEntry: false, forceLoad: false }}); }})").WaitAsync(LongerThanItEverTakes);

        await Expect(Page.Locator("dialog:modal")).ToHaveCountAsync(0);
        await ExpectThePageAnswersAsync();
    }

    private async Task OpenLoadedAsync()
    {
        await PressAsync("load");
        await ExpectOpenAsync("loaded");
        await ExpectStepAsync();
    }

    private Task<int> ScrolledAsync() => Page.EvaluateAsync<int>("Math.round(scrollY)");
}
