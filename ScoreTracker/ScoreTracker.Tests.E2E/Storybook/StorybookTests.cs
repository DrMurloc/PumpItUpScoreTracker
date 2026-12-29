using System.Net;
using ScoreTracker.Storybook;
using ScoreTracker.Storybook.Examples.Button;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class StorybookTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Fact]
    [Trait("Verifies", "STORY-003")]
    public async Task APageIsWholeForAReaderThatRunsNoScript()
    {
        var html = WebUtility.HtmlDecode(await storybook.Http.GetStringAsync("/Components/Button")).ReplaceLineEndings("\n");

        Assert.Contains("Delete account</span></button>", html);
        Assert.Contains(ExampleFile.TextOf(typeof(DangerAndCaution)), html);
        Assert.Contains("The reason it’s off, printed under it and read with it.", html);
        Assert.Contains("aria-busy=\"true\" inert", html);
    }

    [Fact]
    [Trait("Verifies", "STORY-005")]
    public async Task SearchOpensWithASlashAndFindsAPageByAnotherWord()
    {
        var page = await storybook.OpenAsync("/Components");

        await page.Keyboard.PressAsync("/");
        await page.Keyboard.TypeAsync("tooltip");
        await Expect(page.Locator("#find-list [aria-selected=true] b")).ToHaveTextAsync("Help tip");
        await page.Keyboard.PressAsync("Enter");

        await Expect(page).ToHaveURLAsync($"{storybook.Http.BaseAddress}Components/HelpTip");
    }

    [Fact]
    [Trait("Verifies", "STORY-005")]
    public async Task ATitleThatStartsWithWhatWasTypedComesFirstAndASlashInABoxIsASlash()
    {
        var page = await storybook.OpenAsync("/Components/TextLink");

        await page.Keyboard.PressAsync("/");
        await page.Keyboard.TypeAsync("ico");
        await Expect(page.Locator("#find-list a").First).ToContainTextAsync("Icon");
        await page.Keyboard.TypeAsync("/n");

        await Expect(page.Locator("#find-box")).ToHaveValueAsync("ico/n");
    }

    [Theory]
    [Trait("Verifies", "LIB-002")]
    [InlineData("/Components/Button", ".ex .piu-btn[data-size=small]")]
    [InlineData("/Components/IconButton", ".pg-sizes .piu-iconbtn[data-size=small]")]
    public async Task AFingerHas44PixelsHoweverSmallItIsDrawn(string address, string part)
    {
        var page = await storybook.OpenAsync(address, 390);
        var button = page.Locator(part).First;
        await button.ScrollIntoViewIfNeededAsync();
        await button.EvaluateAsync("b => { b.taps = 0; b.addEventListener('click', () => b.taps++); }");
        var box = (await button.BoundingBoxAsync())!;
        Assert.Equal(32, box.Height);
        var (x, y, across) = (box.X + box.Width / 2, box.Y + box.Height / 2, Math.Max(box.Width, 44) / 2 - 1);

        foreach (var (left, top) in new[] { (-across, 0f), (across, 0f), (0f, -21f), (0f, 21f) })
            await page.Mouse.ClickAsync(x + left, y + top);

        Assert.Equal(4, await button.EvaluateAsync<int>("b => b.taps"));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public async Task TheKeyboardReachesEachWithTheSameRing()
    {
        var rings = new List<string>();
        foreach (var (address, part) in new[]
                 {
                     ("/Components/TextLink", ".piu-link"), ("/Components/Button", ".ex .piu-btn"), ("/Components/IconButton", ".ex .piu-iconbtn")
                 })
        {
            var page = await storybook.OpenAsync(address);
            await page.Locator(part).First.EvaluateAsync("e => { const before = document.createElement('button'); e.before(before); before.focus(); }");
            await page.Keyboard.PressAsync("Tab");
            rings.Add(await page.Locator(part).First.EvaluateAsync<string>(
                "e => { const s = getComputedStyle(e); return document.activeElement === e ? `${s.outlineWidth} ${s.outlineStyle} ${s.outlineColor}` : 'not reached'; }"));
        }

        Assert.Matches("^2px solid rgb", Assert.Single(rings.Distinct()));
    }
}
