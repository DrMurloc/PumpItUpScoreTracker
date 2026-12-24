using Microsoft.AspNetCore.Builder;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class StorybookFixture : IAsyncLifetime
{
    private WebApplication? _app;
    private IPlaywright? _playwright;

    public HttpClient Http { get; private set; } = null!;

    public IBrowser Browser { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _app = StorybookHost.Create();
        await _app.StartAsync();
        Http = new HttpClient { BaseAddress = new Uri(_app.Urls.First()) };

        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exitCode != 0)
            throw new InvalidOperationException($"`playwright install chromium` failed with exit code {exitCode}.");
        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    public Task<IPage> OpenAsync(string address, int width = 1280)
    {
        return OpenAsync(address, new BrowserNewPageOptions
        {
            BaseURL = Http.BaseAddress!.ToString(), ViewportSize = new ViewportSize { Width = width, Height = 800 }
        });
    }

    private async Task<IPage> OpenAsync(string address, BrowserNewPageOptions options)
    {
        var page = await Browser.NewPageAsync(options);
        await page.GotoAsync(address);
        return page;
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null) await Browser.DisposeAsync();
        _playwright?.Dispose();
        Http?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
    }
}

[CollectionDefinition("Storybook")]
public sealed class StorybookCollection : ICollectionFixture<StorybookFixture>;
