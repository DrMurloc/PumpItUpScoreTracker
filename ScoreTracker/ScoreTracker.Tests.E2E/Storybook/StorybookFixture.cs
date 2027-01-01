using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class StorybookFixture : IAsyncLifetime
{
    public static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(60);

    private const int LongestWaitOnABusyMachine = 180_000;
    private const int MostTries = 3;
    private const string NotesALostScript = "addEventListener('error', e => { if (e.target.localName === 'script') window.lostAScript = true; }, true);";
    private const string LostAFile = """
        () => {
          const isEmpty = link => { try { return !link.sheet.cssRules.length; } catch { return true; } };
          return window.lostAScript === true || [...document.querySelectorAll('link[rel=stylesheet]')].some(link => link.href.startsWith(location.origin) && isEmpty(link));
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

    public async Task<IPage> OpenAsync(string address, int width = 1280, Engine engine = Engine.Chrome)
    {
        if (_open is not null) await _open.CloseAsync();
        _open = await BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = 800 } }, _ => { });
        await _open.GotoAsync(address);
        return _open;
    }

    public static async Task OpenWithItsFilesAsync(IPage page, Func<Task> open)
    {
        await open();
        for (var tries = 1; tries < MostTries && await page.EvaluateAsync<bool>(LostAFile); tries++) await open();
    }

    public static Task UntilItHasLoadedAsync(IPage page) => page.WaitForFunctionAsync("() => document.readyState === 'complete'");

    public async Task<IPage> BlankAsync(Engine engine, BrowserNewPageOptions options, Action<string> asksTheInternet, bool ownClipboard = false, bool wholeChrome = false, bool backButton = false)
    {
        options.BaseURL ??= Http.BaseAddress!.ToString();
        options.IgnoreHTTPSErrors = true;
        var page = backButton ? await _storybook.InAChromeWithItsBackButtonAsync(options) : await NewPageAsync();
        page.SetDefaultTimeout(LongestWaitOnABusyMachine);
        await page.AddInitScriptAsync(NotesALostScript);
        page.Request += (_, request) =>
        {
            if (IsOutside(request.Url) && !MadeUpInternet.Answers(request.Url, request.ResourceType)) asksTheInternet(request.Url);
        };
        if (RunningStorybook.HasTooFewLinesForTheInternet(engine)) await page.Context.RouteAsync(IsOutside, MadeUpInternet.AnswerAsync);
        return page;

        async Task<IPage> NewPageAsync()
        {
            var isItsOwn = ownClipboard || wholeChrome;
            var browser = isItsOwn ? await _storybook.BrowserOfItsOwnAsync(engine, wholeChrome) : await _storybook.SharedBrowserAsync(engine);
            var opened = await browser.NewPageAsync(options);
            if (isItsOwn) opened.Close += (_, _) => _ = browser.CloseAsync();
            return opened;
        }

        bool IsOutside(string address) => address.StartsWith("http", StringComparison.Ordinal) && !address.StartsWith(options.BaseURL, StringComparison.Ordinal);
    }
}
