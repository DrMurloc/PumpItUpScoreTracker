using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class SessionCardsTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    private const string Heights = "tries => [...tries.querySelectorAll('.try > i')].map(column => Math.round(column.getBoundingClientRect().height / (tries.querySelector('.try > small').getBoundingClientRect().top - 3 - tries.getBoundingClientRect().top) * 100)).join(', ')";

    private const string DaysInSight = """
        tries => [...tries.querySelectorAll('.try > small')].filter(day => {
          const words = document.createRange(), box = day.getBoundingClientRect(); words.selectNodeContents(day); const at = words.getBoundingClientRect();
          return day.textContent && at.top < box.bottom - 1;
        }).map(day => day.textContent)
        """;

    [Theory]
    [Trait("Verifies", "GAMELIB-026")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AColumnIsAsHighAsThePlayGotAndDaysWithoutRoomGiveWayToTheFirstAndTheLast(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Tries", engine: engine);
        var (medium, large) = (page.Locator("#up-to-the-pass .piu-tries").First, page.Locator("#up-to-the-pass .piu-tries").Last);
        var (wide, narrow) = (page.Locator("#the-days .piu-tries").First, page.Locator("#the-days .piu-tries").Last);
        await page.EvaluateAsync("document.fonts.ready");

        Assert.Equal("38, 60, 12, 81, 100", await medium.EvaluateAsync<string>(Heights));
        Assert.Equal("38, 60, 12, 81, 100", await large.EvaluateAsync<string>(Heights));
        Assert.Equal(["3 Aug", "11 Aug", "24 Aug", "6 Sep", "19 Sep", "3 Oct", "17 Oct", "8 Nov"], await wide.EvaluateAsync<string[]>(DaysInSight));
        Assert.Equal(["3 Aug", "8 Nov"], await narrow.EvaluateAsync<string[]>(DaysInSight));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheLastColumnPassesTheLineAndTheFirstSessionLiesDown(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Climb", engine: engine);

        var tops = await page.Locator("#three-sizes .piu-climb:not([data-size])").EvaluateAsync<double[]>("climb => [climb.querySelector('b'), ...climb.querySelectorAll('.cols > i')].map(part => part.getBoundingClientRect().top)");
        Assert.Equal(21, tops.Length);
        Assert.True(tops[^1] < tops[0]);
        Assert.All(tops[1..^1], top => Assert.True(top > tops[0]));

        var share = await page.Locator("#the-first-sessions .piu-climb[data-one] > i").EvaluateAsync<double>("bar => bar.offsetWidth / (bar.parentElement.offsetWidth - 8 - bar.nextElementSibling.offsetWidth)");
        Assert.InRange(share, .56, .58);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhereThePageIsNarrowTheHistoryStandsUnderTheNumberAndOnADeskUnderTheWords(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/BuiltCard", engine: engine);
        const string stands = "card => { const [value, line, pic] = ['.value', '.line', '.pic'].map(part => card.querySelector(part).getBoundingClientRect()); return pic.left >= line.right ? pic.top >= value.bottom ? 'under the number' : 'beside' : pic.top >= line.bottom ? 'under the words' : 'over them'; }";
        var (phone, desk) = (page.Locator(".ex-phone .piu-built"), page.Locator("[data-scaled] .pg-cards:not([data-few]) .piu-built"));
        var alone = page.Locator("[data-scaled] .pg-cards[data-few] .piu-built").First;

        Assert.Equal("under the words", await phone.Nth(0).EvaluateAsync<string>(stands));
        Assert.Equal("under the number", await phone.Nth(1).EvaluateAsync<string>(stands));
        Assert.Equal("under the number", await phone.Nth(2).EvaluateAsync<string>(stands));
        Assert.Equal("under the words", await phone.Nth(3).EvaluateAsync<string>(stands));
        for (var card = 0; card < 5; card++) Assert.Equal("under the words", await desk.Nth(card).EvaluateAsync<string>(stands));
        Assert.Equal("beside", await alone.EvaluateAsync<string>(stands));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EightSessionsFitOnAPhoneAndPlaysWithoutOneAreNotReached(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/SessionCard", engine: engine);
        var phone = page.Locator(".ex-phone .piu-sessioncard");

        foreach (var card in await phone.AllAsync()) Assert.InRange((await card.BoundingBoxAsync())!.Height, 80, 108);
        await Expect(phone.Last).ToBeDisabledAsync();
        await phone.Nth(2).FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        Assert.False(await phone.Last.EvaluateAsync<bool>("card => card === document.activeElement"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheButtonOfAnImportKeepsTheKeyboardFromThePressToTheEnd(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/ImportBar", engine: engine);
        var bar = page.Locator("#from-the-press-to-the-end .live:not([aria-busy]) .piu-importbar");
        var button = bar.Locator(".piu-btn");
        await button.FocusAsync();
        await button.EvaluateAsync("button => { button.lost = 0; button.addEventListener('blur', () => { button.lost++; }); }");

        await page.Keyboard.PressAsync("Enter");
        await Expect(button).ToHaveAttributeAsync("aria-busy", "true");
        await Expect(button).ToHaveTextAsync("Importing");
        await page.Keyboard.PressAsync("Enter");
        await Expect(bar.Locator("[role=progressbar]")).ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await Expect(bar).ToHaveAttributeAsync("data-tone", "ok", new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });

        await Expect(button).ToBeFocusedAsync();
        Assert.Equal(0, await button.EvaluateAsync<int>("button => button.lost"));
    }

    [Theory]
    [InlineData(ReducedMotion.NoPreference, true)]
    [InlineData(ReducedMotion.Reduce, false)]
    public async Task TheThinBarMovesUnlessLessMotionIsAskedFor(ReducedMotion wish, bool moves)
    {
        var page = await storybook.OpenAsync("/Components/ImportBar");
        await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = wish });

        await page.WaitForFunctionAsync("moves => document.querySelector('#every-state .track[data-open] > i').getAnimations().length > 0 === moves", moves);
        Assert.Equal(moves, await page.Locator("#every-state .track:not([data-open]) > i").EvaluateAsync<bool>("bar => parseFloat(getComputedStyle(bar).transitionDuration) > .1"));
    }
}
