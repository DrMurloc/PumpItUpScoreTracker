using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

internal sealed class RunningStorybook
{
    private const int OutlastsABusyMachine = 30_000;
    private static readonly string[] PaintsNothing = ["--force-gpu-mem-available-mb=1", "--log-level=3"];

    private static readonly Lazy<Task<RunningStorybook>> TheOne = new(StartAsync);

    private readonly ConcurrentDictionary<Engine, Lazy<Task<IBrowser>>> _browsers = new();
    private readonly MadeUpInternet _internet = new();
    private readonly IPlaywright _playwright;

    private RunningStorybook(WebApplication site, IPlaywright playwright) =>
        (Http, _playwright) = (new HttpClient { BaseAddress = new Uri(site.Urls.First()) }, playwright);

    public HttpClient Http { get; }

    public static Task<RunningStorybook> GetAsync() => TheOne.Value;

    public static bool HasTooFewLinesForTheInternet(Engine engine) => engine == Engine.Safari && OperatingSystem.IsWindows();

    public Task<IBrowser> SharedBrowserAsync(Engine engine) => _browsers.GetOrAdd(engine, each => new Lazy<Task<IBrowser>>(() => InstallAndLaunchAsync(each))).Value;

    public async Task<IBrowser> BrowserOfItsOwnAsync(Engine engine, bool wholeChrome = false)
    {
        await SharedBrowserAsync(engine);
        return await LaunchAsync(engine, wholeChrome);
    }

    public async Task<IPage> InAChromeWithItsBackButtonAsync(BrowserNewPageOptions options)
    {
        await SharedBrowserAsync(Engine.Chrome);
        var button = new ChromesBackButton();
        var chrome = await _playwright.Chromium.LaunchPersistentContextAsync(button.Profile, new BrowserTypeLaunchPersistentContextOptions
        {
            Channel = "chromium", Args = [.. PaintsNothing, .. button.Arguments], Proxy = new Proxy { Server = _internet.Address, Bypass = "127.0.0.1" },
            BaseURL = options.BaseURL, IgnoreHTTPSErrors = options.IgnoreHTTPSErrors, ViewportSize = options.ViewportSize, IsMobile = options.IsMobile, HasTouch = options.HasTouch
        });
        chrome.Close += (_, _) => button.Dispose();
        var page = chrome.Pages[0];
        page.Close += (_, _) => _ = chrome.CloseAsync();
        return page;
    }

    private static async Task<RunningStorybook> StartAsync()
    {
        Assertions.SetDefaultExpectTimeout(OutlastsABusyMachine);
        var site = StorybookHost.Create();
        await site.StartAsync();
        return new RunningStorybook(site, await Playwright.CreateAsync());
    }

    private async Task<IBrowser> InstallAndLaunchAsync(Engine engine)
    {
        var name = engine == Engine.Safari ? "webkit" : "chromium";
        var exitCode = await Task.Run(() => Microsoft.Playwright.Program.Main(["install", name]));
        if (exitCode != 0) throw new InvalidOperationException($"`playwright install {name}` failed with exit code {exitCode}.");
        return await LaunchAsync(engine);
    }

    private Task<IBrowser> LaunchAsync(Engine engine, bool wholeChrome = false)
    {
        var outside = new Proxy { Server = _internet.Address, Bypass = "127.0.0.1" };
        return engine == Engine.Safari
            ? _playwright.Webkit.LaunchAsync(new BrowserTypeLaunchOptions { Proxy = HasTooFewLinesForTheInternet(engine) ? null : outside })
            : _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Proxy = outside, Args = PaintsNothing, Channel = wholeChrome ? "chromium" : null });
    }
}
