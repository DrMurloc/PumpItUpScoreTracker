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

    [Theory]
    [Trait("Verifies", "GAMELIB-036")]
    [InlineData(Engine.Chrome)]
    public async Task ItsNameCanBeReadOnAWhiteJacketInEveryMix(Engine engine)
    {
        await OpenAsync("LiveDraws", engine);

        var contrasts = await Page.EvaluateAsync<double[]>(ContrastOnWhite);

        Assert.Equal(15, contrasts.Length);
        Assert.All(contrasts, contrast => Assert.True(contrast >= LeastContrast, string.Join(' ', contrasts)));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-033")]
    [InlineData(Engine.Chrome)]
    public async Task AllOfItTakesThePressAndSoDoesTheSignOnIt(Engine engine)
    {
        await OpenAsync("LiveDraws", engine);
        var pressed = 0;

        foreach (var at in new[] { 0, 1 })
        {
            var card = (await Page.Locator("#whole > li").Nth(at).BoundingBoxAsync())!;
            var sign = (await Page.Locator("#whole > li").Nth(at).Locator(".fate").BoundingBoxAsync())!;
            foreach (var (x, y) in new[] { (sign.X + sign.Width / 2, sign.Y + sign.Height / 2), (card.X + 8, card.Y + card.Height - 8), (card.X + card.Width / 2, card.Y + card.Height / 2) })
            {
                await Page.Mouse.ClickAsync(x, y);
                await Expect(Box("pressed")).ToHaveTextAsync($"{++pressed}");
            }
        }
    }
}
