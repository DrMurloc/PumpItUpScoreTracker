using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Support;

internal static class LostLine
{
    private const string Reconnecting = "#components-reconnect-modal:is(.components-reconnect-show, .components-reconnect-retrying)";

    public static async Task LoseTheLineAsync(this IPage page, Relay line)
    {
        var here = page.Url;
        await page.RouteAsync("**/_blazor/negotiate**", route => page.Url == here ? route.AbortAsync() : route.ContinueAsync());
        line.Cut();
        line.Restore();
        await Expect(page.Locator(Reconnecting)).ToHaveCountAsync(1);
    }

    public static async Task GetTheLineBackAsync(this IPage page)
    {
        await page.UnrouteAllAsync();
        await Expect(page.Locator("[data-offline]")).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
    }

    public static async Task PressAsync(this IPage page, ILocator what)
    {
        await what.ScrollIntoViewIfNeededAsync();
        var box = (await what.BoundingBoxAsync())!;
        await page.Mouse.ClickAsync(box.X + box.Width / 2, box.Y + box.Height / 2);
    }
}
