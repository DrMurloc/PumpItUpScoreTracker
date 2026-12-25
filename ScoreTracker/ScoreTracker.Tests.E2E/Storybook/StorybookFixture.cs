using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class StorybookFixture : IAsyncLifetime
{
    private const int OutlastsABusyMachine = 30_000;
    private const string Picture = """<svg xmlns="http://www.w3.org/2000/svg" width="320" height="180"><rect width="320" height="180" fill="gray"/></svg>""";

    private readonly ConcurrentDictionary<Engine, Lazy<Task<IBrowser>>> _browsers = new();
    private WebApplication? _app;
    private IPlaywright? _playwright;
    private IPage? _open;

    public HttpClient Http { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Assertions.SetDefaultExpectTimeout(OutlastsABusyMachine);
        _app = StorybookHost.Create();
        await _app.StartAsync();
        Http = new HttpClient { BaseAddress = new Uri(_app.Urls.First()) };

        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium", "webkit"]);
        if (exitCode != 0)
            throw new InvalidOperationException($"`playwright install chromium webkit` failed with exit code {exitCode}.");
        _playwright = await Playwright.CreateAsync();
    }

    public async Task<IPage> OpenAsync(string address, int width = 1280, Engine engine = Engine.Chrome)
    {
        if (_open is not null) await _open.CloseAsync();
        _open = await BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = 800 } }, _ => { });
        await _open.GotoAsync(address);
        return _open;
    }

    public async Task<IPage> BlankAsync(Engine engine, BrowserNewPageOptions options, Action<string> asksTheInternet)
    {
        var browser = await _browsers.GetOrAdd(engine, _ => new Lazy<Task<IBrowser>>(() =>
            (engine == Engine.Safari ? _playwright!.Webkit : _playwright!.Chromium).LaunchAsync())).Value;
        options.BaseURL ??= Http.BaseAddress!.ToString();
        var page = await browser.NewPageAsync(options);
        await page.RouteAsync(new Regex($"^(?!{Regex.Escape(options.BaseURL)}|data:|blob:)", RegexOptions.None, TimeSpan.FromSeconds(1)),
            route => AnswerAsync(route, asksTheInternet));
        return page;
    }

    public async Task DisposeAsync()
    {
        foreach (var browser in _browsers.Values) await (await browser.Value).DisposeAsync();
        _playwright?.Dispose();
        Http?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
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

[CollectionDefinition("Storybook")]
public sealed class StorybookCollection : ICollectionFixture<StorybookFixture>;
