using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public abstract class WeekTest(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string TheReelStandsStill = """
        () => { const at = document.querySelector('.wk-bar .rail').scrollLeft; window.stood = at === window.stoodAt ? window.stood + 1 : 0; window.stoodAt = at; return window.stood > 30; }
        """;

    private readonly List<string> _broken = [];
    private readonly List<string> _asked = [];

    protected IPage Page { get; private set; } = null!;

    protected IReadOnlyList<string> Asked => _asked;

    protected ILocator Now => Page.Locator(".wk-boards .lies[data-pos=now]");

    protected ILocator Latest => Page.Locator(".wk-latest");

    protected ILocator Month => Page.Locator(".wk-month > [data-board]:visible");

    protected ILocator WeekTab => Tabs.First;

    protected ILocator MonthTab => Tabs.Nth(1);

    protected ILocator LatestTab => Tabs.Last;

    private ILocator Tabs => Page.Locator(".wk-line .piu-tabs > a");

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await Page.CloseAsync();
        Assert.Empty(_broken);
    }

    protected async Task OpenAsync(Engine engine, int width, string query = "?knows", int height = 844, Func<IPage, Task>? before = null)
    {
        Page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = height }, HasTouch = width < 960 }, _ => { });
        Page.PageError += (_, error) => _broken.Add(error);
        await Page.GotoAsync("/Panel");
        if (before != null) await before(Page);
        await StorybookFixture.OpenWithItsFilesAsync(Page, () => Page.GotoAsync($"/OpenWeek{query}"));
        Page.Request += (_, request) =>
        {
            if (request.Url.StartsWith("http://127.0.0.1", StringComparison.Ordinal) && !request.Url.Contains("/_blazor", StringComparison.Ordinal) && !request.Url.Contains("/fonts/", StringComparison.Ordinal)) _asked.Add(request.Url);
        };
    }

    protected ILocator Chip(string group) => Page.Locator(".wk-who").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = group, Exact = true });

    protected Task TheReelRestsAsync() => Page.WaitForFunctionAsync(TheReelStandsStill);

    protected Task ThePageIsLoadedAsync() => Page.WaitForFunctionAsync("() => document.readyState === 'complete'");

    protected Task BackAsync() => Page.EvaluateAsync("history.back()");

    protected Task ExpectOpenAsync(string chart) => Expect(Now).ToHaveAttributeAsync("data-key", chart);

    protected Task ExpectAddressAsync(string query)
    {
        var parts = query.TrimStart('?').Split('&');
        var inAnyOrder = string.Concat(parts.Select(part => $"(?=[^#]*[?&]{Regex.Escape(part)}(?:&|$))"));
        return Expect(Page).ToHaveURLAsync(new Regex($"^{inAnyOrder}[^?#]*\\?[^&#]*(?:&[^&#]*){{{parts.Length - 1}}}$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    protected Task ExpectToHaveLeftAsync() => Expect(Page).ToHaveURLAsync(new Regex("/Panel$", RegexOptions.None, TimeSpan.FromSeconds(1)));
}
