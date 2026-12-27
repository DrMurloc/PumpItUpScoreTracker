using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class StepTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string AfterTheSoftLoad = "Blazor.addEventListener('enhancedload', () => setTimeout(done, 50));";

    [Theory]
    [InlineData("leave", Engine.Chrome)]
    [InlineData("leave-later", Engine.Chrome)]
    [InlineData("leave", Engine.Safari)]
    [InlineData("leave-later", Engine.Safari)]
    public async Task AHandlerThatClosesItsDialogAndLeavesThePageGetsThere(string button, Engine engine)
    {
        await OpenLoadedAsync(engine);

        await PressAsync(button);

        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Rows");
        await Expect(Button("Open paradoxx")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AHandlerThatClosesItsDialogAndLoadsThePageAgainDoes(Engine engine)
    {
        await OpenLoadedAsync(engine);
        await Page.EvaluateAsync("window.before = true");

        await PressAsync("again");

        await Page.WaitForFunctionAsync("window.before === undefined && +document.querySelector('#ticks')?.textContent > 0");
        await ExpectClosedAsync("loaded");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAddressWrittenRightAfterClosingStays(Engine engine)
    {
        await OpenAsync("Plain", engine);
        foreach (var late in new[] { 0, 1, 2, 3, 5, 10, 30 })
        {
            await OpenDialogAsync("side");
            await ExpectStepAsync();

            await Page.EvaluateAsync("""
                late => new Promise(done => {
                  document.querySelector('#side').close();
                  setTimeout(() => { history.pushState(null, '', `/Lab/Plain?late=${late}`); setTimeout(done, 200); }, late);
                })
                """, late);

            Assert.Equal($"?late={late}", await Page.EvaluateAsync<string>("location.search"));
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
            await Page.WaitForTimeoutAsync(300);

            Assert.Equal($"{way}: {at}", $"{way}: {await ScrolledAsync()}");
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData("Blazor.navigateTo(location.href, { replaceHistoryEntry: true, forceLoad: false })", Engine.Chrome)]
    [InlineData("history.pushState(null, '', '/Lab/Plain?type=d'); history.back()", Engine.Chrome)]
    [InlineData("Blazor.navigateTo(location.href, { replaceHistoryEntry: true, forceLoad: false })", Engine.Safari)]
    [InlineData("history.pushState(null, '', '/Lab/Plain?type=d'); history.back()", Engine.Safari)]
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
    [InlineData(Engine.Safari)]
    public async Task ASoftLoadOfAnotherPageTakesItAway(Engine engine)
    {
        await OpenAsync("Plain", engine);
        await OpenDialogAsync("words");
        await ExpectStepAsync();

        await Page.EvaluateAsync($"() => new Promise(done => {{ {AfterTheSoftLoad} Blazor.navigateTo('/Lab/Twin', {{ replaceHistoryEntry: false, forceLoad: false }}); }})").WaitAsync(LongerThanItEverTakes);

        await Expect(Page.Locator("dialog:modal")).ToHaveCountAsync(0);
        await ExpectThePageAnswersAsync();
    }

    private async Task OpenLoadedAsync(Engine engine)
    {
        await OpenAsync("Live", engine);
        await PressAsync("load");
        await ExpectOpenAsync("loaded");
        await ExpectStepAsync();
    }

    private Task<int> ScrolledAsync() => Page.EvaluateAsync<int>("Math.round(scrollY)");
}
