using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DrawsTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const double LeastContrast = 4.5;

    private const string ContrastOnWhite = """
        () => [...document.querySelectorAll('.on-white .called')].map(chip => {
          const pen = document.createElement('canvas').getContext('2d', { willReadFrequently: true }), light = values => values.slice(0, 3).map(value => value / 255).map(value => value <= .04045 ? value / 12.92 : ((value + .055) / 1.055) ** 2.4).reduce((sum, value, at) => sum + value * [.2126, .7152, .0722][at], 0);
          const lay = (...colors) => { for (const color of colors) { pen.fillStyle = color; pen.fillRect(0, 0, 1, 1); } return light([...pen.getImageData(0, 0, 1, 1).data]); };
          const { backgroundColor, color } = getComputedStyle(chip), [ground, ink] = [lay('white', backgroundColor), lay('white', backgroundColor, color)]; return (Math.max(ground, ink) + .05) / (Math.min(ground, ink) + .05);
        })
        """;

    private const string WhenEachTurns = "list => [...document.querySelectorAll(`#${list} > .piu-drawn`)].map(card => Math.min(...card.getAnimations({ subtree: true }).filter(({ animationName }) => animationName?.startsWith('piu-turn')).map(turn => turn.effect.getTiming().delay)))";

    [Theory]
    [Trait("Verifies", "GAMELIB-032")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItsNameCanBeReadOnAWhiteJacketInEveryMixAndALongOneEndsInDots(Engine engine)
    {
        await OpenAsync("LiveDraws", engine);

        var contrasts = await Page.EvaluateAsync<double[]>(ContrastOnWhite);

        Assert.Equal(15, contrasts.Length);
        Assert.All(contrasts, contrast => Assert.True(contrast >= LeastContrast, string.Join(' ', contrasts)));
        Assert.Equal("ellipsis true", await Page.EvaluateAsync<string>("() => { const name = [...document.querySelectorAll('.on-white .song')][2]; return `${getComputedStyle(name).textOverflow} ${name.scrollWidth > name.clientWidth}`; }"));
        Assert.Equal(["none"], (await Page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('.on-white .piu-tile')].map(tile => getComputedStyle(tile, '::before').display)")).Distinct());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-032")]
    [InlineData("#long .name", Engine.Chrome)]
    [InlineData("#long .name", Engine.Safari)]
    [InlineData("#white-xx > :last-child > .piu-tile", Engine.Chrome)]
    [InlineData("#white-xx > :last-child > .piu-tile", Engine.Safari)]
    public async Task ANameThatIsCutIsWholeInItsTip(string card, Engine engine)
    {
        await OpenAsync("LiveDraws", engine);

        await Page.Locator(card).HoverAsync();

        await Expect(Page.Locator(".piu-tip:popover-open")).ToContainTextAsync("Kagamine Len/GUMI");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-033")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AllOfItTakesThePressAndTheSignStandsAtTheTopRightOrAtTheEnd(Engine engine)
    {
        await OpenAsync("LiveDraws", engine);
        var pressed = 0;

        foreach (var at in new[] { 0, 1 })
        {
            var card = (await Page.Locator("#whole > li").Nth(at).BoundingBoxAsync())!;
            var sign = (await Page.Locator("#whole > li").Nth(at).Locator(".fate").BoundingBoxAsync())!;
            Assert.True(card.X + card.Width - sign.X - sign.Width < 20, $"{sign.X} in {card.X}");
            foreach (var (x, y) in new[] { (sign.X + sign.Width / 2, sign.Y + sign.Height / 2), (card.X + 8, card.Y + card.Height - 8), (card.X + card.Width / 2, card.Y + card.Height / 2) })
            {
                await Page.Mouse.ClickAsync(x, y);
                await Expect(Box("pressed")).ToHaveTextAsync($"{++pressed}");
            }
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-033")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task UnderItsLeastWidthTheNameMakesWayAndTheSignStays(Engine engine)
    {
        await OpenAsync("LiveDraws", engine);

        await Expect(Page.Locator("#narrow .called")).ToBeHiddenAsync();
        await Expect(Page.Locator("#narrow .fate")).ToBeVisibleAsync();
        await Expect(Page.Locator("#narrow-no-more .called")).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-035")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task CardsTurnOverATenthOfASecondApartAndRowsLieThereAtOnce(Engine engine)
    {
        await OpenAsync("LiveDraws", engine, before: page => page.AddInitScriptAsync("document.addEventListener('animationstart', ({ target }) => { for (const turn of target.getAnimations({ subtree: true })) turn.pause(); }, true);"));
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));

        await PressAsync("deal");
        await Page.WaitForFunctionAsync("document.querySelectorAll('#dealt > [data-turns]').length === 3");

        Assert.Equal([0, 100, 200], (await Page.EvaluateAsync<double[]>(WhenEachTurns, "dealt")).Select(delay => Math.Round(delay)));
        Assert.Equal(0, await Page.EvaluateAsync<int>("() => document.querySelector('#rows').getAnimations({ subtree: true }).length"));
        await Expect(Page.Locator("#rows .name").First).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-035")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithLessMotionTheyLieThereAtOnce(Engine engine)
    {
        await OpenAsync("LiveDraws", engine, before: page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

        await PressAsync("deal");
        await Page.WaitForFunctionAsync("document.querySelectorAll('#dealt > [data-turns]').length === 3");

        Assert.Equal(0, await Page.EvaluateAsync<int>("() => document.querySelector('#dealt').getAnimations({ subtree: true }).filter(({ animationName }) => animationName).length"));
        Assert.Equal("none", await Page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('#dealt > li'), '::before').display"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItsDotsOpenABoxThatIsDrawnOnThePress(Engine engine)
    {
        await OpenAsync("LiveDraws", engine);
        await Expect(Box("its-box")).ToHaveCountAsync(0);

        await Page.Locator("#asked .dots > button").ClickAsync();

        await Expect(Page.Locator("#its-box:popover-open")).ToContainTextAsync("Swap, keep or take out");
        await Expect(Page.Locator("#asked .dots > button")).ToHaveAttributeAsync("aria-expanded", "true");
    }
}
