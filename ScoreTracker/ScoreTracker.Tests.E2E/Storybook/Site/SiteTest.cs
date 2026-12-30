using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public abstract class SiteTest(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Reconnecting => Page.Locator("#components-reconnect-modal:is(.components-reconnect-show, .components-reconnect-retrying)");

    protected async Task LoseTheConnectionAsync()
    {
        var here = Page.Url;
        await Page.RouteAsync("**/_blazor/**", route => Page.Url == here ? route.AbortAsync() : route.ContinueAsync());
        Line.Cut();
        Line.Restore();
        await Expect(Reconnecting).ToHaveCountAsync(1, Patiently);
    }

    protected async Task GetTheConnectionBackAsync()
    {
        await Page.UnrouteAllAsync();
        await Expect(Reconnecting).ToHaveCountAsync(0, Patiently);
    }
}
