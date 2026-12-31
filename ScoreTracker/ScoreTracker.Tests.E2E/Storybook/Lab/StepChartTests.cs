using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class StepChartTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Arrows = "UpperLowerCenter";
    private const string Feet = "Left footRight foot";
    private const string FromSecondToSecond = """{ "rows": [ROWS], "holds": [], "segments": [[1, 30, 5, 18, [], null], [45, 50, 9, 21, ["Runs"], null]], "ranges": [], "panels": 5, "meter": 20 }""";

    [Fact]
    public async Task TwoOnOnePageEachKeepToTheirOwnAlsoOnceTheDialogOverTheFirstIsClosed()
    {
        await OpenWithStepsAsync();
        await OpenDialogAsync("chart");
        await Expect(LegendOf("inner")).ToHaveTextAsync(Arrows);

        await PressFeetAsync("inner");
        await Expect(LegendOf("inner")).ToHaveTextAsync(Feet);
        await Expect(LegendOf("outer")).ToHaveTextAsync(Arrows);

        await PressModeAsync("inner", "arrow");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("chart");
        await PressFeetAsync("outer");
        await Expect(LegendOf("outer")).ToHaveTextAsync(Feet);
        await Expect(LegendOf("inner")).ToHaveTextAsync(Arrows);
    }

    [Fact]
    public async Task OneThatCanNotBeReadHidesItselfAndNotThePageBehindTheDialog()
    {
        await OpenWithStepsAsync(isReadable: false);

        await Expect(Page.Locator("#inner[hidden]")).ToHaveCountAsync(1);
        await Expect(Page.Locator("#page")).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    public async Task ATimePickedOnTheSongsLineBringsTheStepsThereWithTheCommentNearestToIt()
    {
        await OpenWithStepsAsync();
        await OpenDialogAsync("chart");
        await SayAsync((8, "first"), (31, "middle"), (47, "last"));

        await PressTheMiddleOfTheLineAsync();
        await ExpectMiddleAsync(30);
        await ExpectSaidAsync("middle");

        await Page.Locator("#chart button.spot").ClickAsync();
        await ExpectMiddleAsync(45);
        await ExpectSaidAsync("last");

        await Page.EvaluateAsync("document.querySelector('.cd-steps').hidden = true");
        await FramesAsync(5);
        await PressTheMiddleOfTheLineAsync();
        await FramesAsync(5);
        await ExpectOpenAsync("chart");
        await Page.EvaluateAsync("document.querySelector('.cd-steps').hidden = false");
        await FramesAsync(5);
        await ExpectMiddleAsync(45);
        await ExpectSaidAsync("last");
    }

    [Fact]
    [Trait("Verifies", "DETAILS-007")]
    public async Task HiddenBehindAnotherTabItKeepsItsPlaceAlsoOutsideADialog()
    {
        await OpenWithStepsAsync();
        await Page.WaitForFunctionAsync("() => outer.stepChartView?.box.scrollHeight > 2000");
        await Page.EvaluateAsync("() => { outer.stepChartView.box.scrollTop = 900; }");

        await Page.EvaluateAsync("() => { page.style.display = 'none'; }");
        await FramesAsync(5);
        await Page.EvaluateAsync("() => { page.style.display = ''; }");
        await FramesAsync(5);

        Assert.Equal(900, await Page.EvaluateAsync<double>("() => outer.stepChartView.box.scrollTop"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    public async Task ATimeAskedForBeforeTheStepsAreShownIsGoneToOnceTheyAre()
    {
        await OpenWithStepsAsync();
        await OpenDialogAsync("chart");
        await SayAsync((8, "first"), (31, "middle"));
        await Page.EvaluateAsync("document.querySelector('.cd-steps').hidden = true");
        await FramesAsync(5);

        await Page.EvaluateAsync("() => { import('/js/step-chart.js').then(steps => steps.bringTo(inner, 30)); }");
        await FramesAsync(5);
        await Page.EvaluateAsync("document.querySelector('.cd-steps').hidden = false");

        await ExpectMiddleAsync(30);
        await ExpectSaidAsync("middle");
    }

    [Fact]
    public async Task WhatAMarkerSaysStandsOverTheDialogAndGoesWithIt()
    {
        await OpenWithStepsAsync();
        await OpenDialogAsync("chart");
        await SayAsync((.5, "first"));

        var at = await Page.EvaluateAsync<double[]>("() => { const view = inner.stepChartView, box = view.box.getBoundingClientRect(), x = view.railX + (view.narrow ? 9 : view.scale.railW >= 90 ? 78 : 64); return [box.left + x, box.top + view.yOf(.5)]; }");
        await Page.Mouse.MoveAsync((float)at[0], (float)at[1]);
        await Expect(Page.Locator(".stepchart-tip:popover-open")).ToContainTextAsync("0:00");
        Assert.True(await Page.EvaluateAsync<bool>("() => { const tip = document.querySelector('.stepchart-tip:popover-open'), box = tip.getBoundingClientRect(); tip.style.pointerEvents = 'auto'; return tip.contains(document.elementFromPoint(box.left + box.width / 2, box.top + box.height / 2)); }"));

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("chart");
        await Expect(Page.Locator(".stepchart-tip:visible")).ToHaveCountAsync(0);
    }

    private ILocator LegendOf(string id) => Page.Locator($"#{id} > [data-stepchart-legend]");

    private Task PressFeetAsync(string id) => PressModeAsync(id, "foot");

    private Task PressModeAsync(string id, string mode) => Page.Locator($"#{id} > [data-stepchart-mode={mode}]").ClickAsync();

    private async Task OpenWithStepsAsync(bool isReadable = true)
    {
        var rows = string.Join(',', Enumerable.Range(1, (int)StepCharts.Long).Select(second => $"[{second}, {1 << second % 5}, {second % 2 * 31}, 4, null]"));
        await OpenAsync("Steps", Engine.Chrome, before: page => page.RouteAsync("**/Charts/StepChart/*", route => isReadable || route.Request.Url.Contains("outer")
            ? route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = FromSecondToSecond.Replace("ROWS", rows) })
            : route.FulfillAsync(new RouteFulfillOptions { Status = 404 })));
    }

    private async Task SayAsync(params (double At, string Id)[] comments)
    {
        await Page.EvaluateAsync("""
            async marks => {
              const steps = await import('/js/step-chart.js'), panel = document.querySelector('#inner > .sc-panel');
              await steps.bindPanel(panel, { invokeMethodAsync: (_, id) => { window.said = id; } });
              await steps.setMarks(panel, marks.map(([t, id]) => ({ t: +t, id, who: id, excerpt: id })));
            }
            """, comments.Select(comment => new[] { $"{comment.At}", comment.Id }).ToArray());
    }

    private async Task PressTheMiddleOfTheLineAsync()
    {
        var line = Page.Locator("#chart .bars");
        await line.ClickAsync(new LocatorClickOptions { Position = new Position { X = (await line.BoundingBoxAsync())!.Width / 2, Y = 4 } });
    }

    private Task ExpectSaidAsync(string id) => Page.WaitForFunctionAsync("id => window.said === id", id);

    private Task ExpectMiddleAsync(double second) => Page.WaitForFunctionAsync(
        "second => { const view = inner.stepChartView, middle = view.tOf(view.box.scrollTop + (view.box.clientHeight - view.panelEl.offsetHeight) / 2); return Math.abs(middle - second) < .1; }", second);
}
