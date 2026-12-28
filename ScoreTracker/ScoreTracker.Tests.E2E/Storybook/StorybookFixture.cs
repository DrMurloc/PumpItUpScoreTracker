using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class StorybookFixture : IAsyncLifetime
{
    public static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(60);

    private const int LongestWaitOnABusyMachine = 90_000;
    private const int MostTries = 3;
    private const string LostAStyleSheet = """
        () => {
          const isEmpty = link => { try { return !link.sheet.cssRules.length; } catch { return true; } };
          return [...document.querySelectorAll('link[rel=stylesheet]')].some(link => link.href.startsWith(location.origin) && isEmpty(link));
        }
        """;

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

    public static async Task GoToWithItsStylesAsync(IPage page, string address)
    {
        await page.GotoAsync(address);
        for (var tries = 1; tries < MostTries && await page.EvaluateAsync<bool>(LostAStyleSheet); tries++) await page.ReloadAsync();
    }

    public async Task<IPage> BlankAsync(Engine engine, BrowserNewPageOptions options, Action<string> asksTheInternet, bool ownClipboard = false, bool wholeChrome = false)
    {
        var isItsOwn = ownClipboard || wholeChrome;
        var browser = isItsOwn ? await _storybook.BrowserOfItsOwnAsync(engine, wholeChrome) : await _storybook.SharedBrowserAsync(engine);
        options.BaseURL ??= Http.BaseAddress!.ToString();
        options.IgnoreHTTPSErrors = true;
        var page = await browser.NewPageAsync(options);
        if (isItsOwn) page.Close += (_, _) => _ = browser.CloseAsync();
        page.SetDefaultTimeout(LongestWaitOnABusyMachine);
        page.Request += (_, request) =>
        {
            if (IsOutside(request.Url) && !MadeUpInternet.Answers(request.Url, request.ResourceType)) asksTheInternet(request.Url);
        };
        if (RunningStorybook.HasTooFewLinesForTheInternet(engine)) await page.RouteAsync(IsOutside, MadeUpInternet.AnswerAsync);
        return page;

        bool IsOutside(string address) => address.StartsWith("http", StringComparison.Ordinal) && !address.StartsWith(options.BaseURL, StringComparison.Ordinal);
    }
}
