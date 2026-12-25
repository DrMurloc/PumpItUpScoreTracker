using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class StorybookFixture : IAsyncLifetime
{
    private const string Picture = """<svg xmlns="http://www.w3.org/2000/svg" width="320" height="180"><rect width="320" height="180" fill="gray"/></svg>""";

    private RunningStorybook _storybook = null!;
    private IPage? _open;

    public HttpClient Http => _storybook.Http;

    public async Task InitializeAsync() => _storybook = await RunningStorybook.GetAsync();

    public async Task DisposeAsync()
    {
        if (_open is not null) await _open.CloseAsync();
    }

    public async Task<IPage> OpenAsync(string address, int width = 1280, Engine engine = Engine.Chrome, bool ownClipboard = false)
    {
        if (_open is not null) await _open.CloseAsync();
        _open = await BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = 800 } }, _ => { }, ownClipboard);
        await _open.GotoAsync(address);
        return _open;
    }

    public async Task<IPage> BlankAsync(Engine engine, BrowserNewPageOptions options, Action<string> asksTheInternet, bool ownClipboard = false)
    {
        var browser = ownClipboard ? await _storybook.BrowserOfItsOwnAsync(engine) : await _storybook.SharedBrowserAsync(engine);
        options.BaseURL ??= Http.BaseAddress!.ToString();
        var page = await browser.NewPageAsync(options);
        if (ownClipboard) page.Close += (_, _) => _ = browser.CloseAsync();
        await page.RouteAsync(new Regex($"^(?!{Regex.Escape(options.BaseURL)}|data:|blob:)", RegexOptions.None, TimeSpan.FromSeconds(1)),
            route => AnswerAsync(route, asksTheInternet));
        return page;
    }

    private static Task AnswerAsync(IRoute route, Action<string> asksTheInternet)
    {
        if (route.Request.ResourceType == "image")
            return route.FulfillAsync(new RouteFulfillOptions { ContentType = "image/svg+xml", Body = Picture });
        if (route.Request.Url.StartsWith("https://fonts.googleapis.com/", StringComparison.Ordinal))
            return route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/css", Body = "" });
        asksTheInternet(route.Request.Url);
        return route.AbortAsync();
    }
}
