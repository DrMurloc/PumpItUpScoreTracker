using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public abstract class RecapTest(StorybookFixture storybook) : LabTest(storybook)
{
    protected const string Opening = "opening";
    protected const string People = "people";
    protected const string Places = "places";
    protected const string Numbers = "numbers";
    protected const string TheSet = "set";
    protected const string Ending = "ending";

    protected const string WhatMoves = "document.getAnimations().length + document.querySelectorAll('.wait, .in').length";

    protected ILocator Sheet => Page.Locator("dialog");

    protected ILocator SheetCalled(string title) => Page.Locator($"dialog[open]:has(h2:text-is('{title}'))");

    protected ILocator DoorOf(string slide) => Page.Locator($".s.{slide} [data-sheet]");

    protected async Task OpenRecapAsync(Engine engine, string what = "", int width = 1280, int height = 800, Func<IPage, Task>? before = null, bool phone = false)
    {
        await OpenAsync($"Recap/{what}", engine, phone, async page =>
        {
            await page.AddInitScriptAsync(PressesFarApart.Script);
            if (engine == Engine.Safari) await page.RouteAsync("**/js/recap.js", ComesAfterItsStylesheetWhichSafariDoesNotSeeToAsync);
            await page.SetViewportSizeAsync(width, height);
            if (before != null) await before(page);
        });
        await UntilItIsReadyAsync();
    }

    protected async Task OpenItAgainAsync(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await Page.GotoAsync("/Lab/Recap");
        await UntilItIsReadyAsync();
    }

    protected async Task TurnToAsync(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await Page.WaitForFunctionAsync("size => innerWidth === size[0] && innerHeight === size[1]", new[] { width, height });
        await FramesAsync(5);
    }

    protected Task UntilItIsReadyAsync() =>
        Page.WaitForFunctionAsync("(slides => slides.length > 0 && slides.every(slide => slide.style.contentVisibility === 'visible' && !slide.classList.contains('in')))([...document.querySelectorAll('.s')])");

    protected async Task GoToAsync(string slide)
    {
        await Page.EvaluateAsync("slide => document.querySelector('.deck').scrollTo({ top: document.querySelector('.s.' + slide).offsetTop, behavior: 'instant' })", slide);
        await ExpectSlideAsync(slide);
        await Page.WaitForFunctionAsync("slide => !document.querySelector('.s.' + slide).matches('.wait, .in')", slide);
    }

    protected Task ExpectSlideAsync(string slide) => ExpectToRestAsync(slide, "Math.abs(slide.getBoundingClientRect().top) < 1");

    protected Task ExpectTheFootOfAsync(string slide) => ExpectToRestAsync(slide, "Math.abs(slide.getBoundingClientRect().bottom - innerHeight) < 1");

    private static async Task ComesAfterItsStylesheetWhichSafariDoesNotSeeToAsync(IRoute route)
    {
        const string onceItIsThere = "await new Promise(done => { const look = () => document.querySelector('link[rel=stylesheet]').sheet ? done() : setTimeout(look, 10); look(); });\n";
        var script = await route.FetchAsync();
        await route.FulfillAsync(new RouteFulfillOptions { Response = script, Body = onceItIsThere + await script.TextAsync() });
    }

    private async Task ExpectToRestAsync(string name, string isInPlace)
    {
        const string marked = "document.querySelectorAll('.s')[[...document.querySelectorAll('.life i')].findIndex(bar => bar.className === 'at')]";
        try
        {
            await Page.WaitForFunctionAsync($"name => {{ const slide = document.querySelector('.s.' + name); return slide === {marked} && {isInPlace}; }}", name);
        }
        catch (TimeoutException)
        {
            Assert.Fail($"Expected to rest on {name}, but the page is on \"{await Page.EvaluateAsync<string>($"{marked}?.className")}\", {await Page.EvaluateAsync<double>("document.querySelector('.deck').scrollTop / innerHeight")} screens down.");
        }
    }
}
