using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

internal sealed class RunningStorybook
{
    private const int OutlastsABusyMachine = 30_000;

    private static readonly Lazy<Task<RunningStorybook>> TheOne = new(StartAsync);

    private readonly ConcurrentDictionary<Engine, Lazy<Task<IBrowser>>> _browsers = new();
    private readonly IPlaywright _playwright;

    private RunningStorybook(WebApplication site, IPlaywright playwright) =>
        (Http, _playwright) = (new HttpClient { BaseAddress = new Uri(site.Urls.First()) }, playwright);

    public HttpClient Http { get; }

    public static Task<RunningStorybook> GetAsync() => TheOne.Value;

    public Task<IBrowser> SharedBrowserAsync(Engine engine) => _browsers.GetOrAdd(engine, each => new Lazy<Task<IBrowser>>(() => InstallAndLaunchAsync(each))).Value;

    public async Task<IBrowser> BrowserOfItsOwnAsync(Engine engine)
    {
        await SharedBrowserAsync(engine);
        return await LaunchAsync(engine);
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

    private Task<IBrowser> LaunchAsync(Engine engine) => (engine == Engine.Safari ? _playwright.Webkit : _playwright.Chromium).LaunchAsync();
}
