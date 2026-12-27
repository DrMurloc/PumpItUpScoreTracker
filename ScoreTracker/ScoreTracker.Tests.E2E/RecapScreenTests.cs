using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapScreenTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private const string TheCounters = """
        [...document.querySelectorAll('.numbers .one .ct')].map(counter => [...counter.querySelectorAll('use')]
            .map(place => `${place.getAttribute('href')} ${place.getAttribute('x')} ${place.className.baseVal}`).join(', ')).join('; ')
        """;
    private const string Judgments = ".numbers .one";
    private const string GradesAndPlates = ".numbers .two";
    private const int LongerThanItWaits = 6_000;

    private string _recap = null!;

    protected override async Task SeedAsync()
    {
        _recap = await ARecapOf("""
            {
              "facts": [],
              "cover": { "mixes": ["Phoenix2"], "isOnKeyboard": false },
              "numbers": {
                "mixes": [{ "mix": "Phoenix2", "plays": 442, "steps": 452671, "minutes": 817 }], "isOnKeyboard": false,
                "judged": { "plays": 430, "perfects": 473212, "greats": 16510, "goods": 8316, "bads": 3437, "misses": 5921 },
                "passes": 435, "grades": { "SSS": 65, "AA": 370 }, "platesOf": "Phoenix2", "plates": { "PerfectGame": 9, "RoughGame": 426 },
                "levels": {}, "songs": 250, "charts": 377
              }
            }
            """);
    }

    private async Task GoToTheMachine()
    {
        await Open(_recap);
        await GoTo("numbers");
        await ExpectSlide("numbers");
    }

    private static async Task ExpectItShows(IPage page, string side)
    {
        foreach (var each in new[] { Judgments, GradesAndPlates })
            await Expect(page.Locator(each)).ToHaveCSSAsync("visibility", each == side ? "visible" : "hidden", new LocatorAssertionsToHaveCSSOptions { Timeout = 15_000 });
    }

    private static Task PressTheLampOf(IPage page, string side)
    {
        return page.Locator(".numbers .lps label").Nth(side == Judgments ? 0 : 1).ClickAsync();
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    public async Task ItsNumbersCountUpToWhatThePageArrivedWithAndThenItGoesOverOnceByItself()
    {
        await Open(_recap);
        var asTheyArrived = await Page.EvaluateAsync<string>(TheCounters);

        await GoTo("numbers");

        await Page.WaitForFunctionAsync($"counters => {TheCounters} !== counters", asTheyArrived);
        await Page.WaitForFunctionAsync($"counters => {TheCounters} === counters", asTheyArrived);
        await ExpectItShows(Page, Judgments);
        await ExpectItShows(Page, GradesAndPlates);

        await PressTheLampOf(Page, Judgments);
        await Page.WaitForTimeoutAsync(LongerThanItWaits);
        await ExpectItShows(Page, Judgments);
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    public async Task AfterAPressItStaysWhereSomebodyLeftIt()
    {
        await GoToTheMachine();

        await PressTheLampOf(Page, GradesAndPlates);
        await ExpectItShows(Page, GradesAndPlates);
        await PressTheLampOf(Page, Judgments);
        await Page.WaitForTimeoutAsync(LongerThanItWaits);

        await ExpectItShows(Page, Judgments);
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    [Trait("Verifies", "DECK-019")]
    public async Task WithLessMotionItWaitsForAPress()
    {
        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await GoToTheMachine();

        await Page.WaitForTimeoutAsync(LongerThanItWaits);
        await ExpectItShows(Page, Judgments);
        await PressTheLampOf(Page, GradesAndPlates);

        await ExpectItShows(Page, GradesAndPlates);
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    [Trait("Verifies", "DECK-016")]
    public async Task WithoutScriptsTheLampsTurnIt()
    {
        await using var browser = await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = Fixture.BaseUrl, JavaScriptEnabled = false });
        var page = await browser.NewPageAsync();
        await page.GotoAsync(_recap);

        await ExpectItShows(page, Judgments);
        await PressTheLampOf(page, GradesAndPlates);

        await ExpectItShows(page, GradesAndPlates);
    }
}
