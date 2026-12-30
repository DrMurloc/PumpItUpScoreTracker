using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.Production;

public sealed class DeployedSite : IAsyncLifetime
{
    private const int Tries = 3;
    private const int AShortAnswer = 100;
    private const string OurDomain = "arroweclip.se";
    private static readonly TimeSpan BetweenTries = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan ARestartTakesAtMost = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan OneLook = TimeSpan.FromSeconds(1);

    private readonly HttpClient _http = new()
    {
        BaseAddress = new Uri(Environment.GetEnvironmentVariable("SITE") ?? "https://piuscores.arroweclip.se"), Timeout = TimeSpan.FromSeconds(30)
    };

    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public string AChartsPage { get; private set; } = "";

    public async Task InitializeAsync()
    {
        await WaitForTheNewBuildAsync();
        var charts = "";
        await UnlessItIsDownAsync(async () => charts = await _http.GetStringAsync("/Charts"));
        AChartsPage = Regex.Match(charts, "href=\"(?<page>/Charts/[a-z0-9-]+/[a-z0-9-]+/[a-z0-9]+)\"", RegexOptions.None, OneLook).Groups["page"].Value;
        Assert.True(AChartsPage.Length > 0, "/Charts links to no chart.");

        Assert.Equal(0, Microsoft.Playwright.Program.Main(["install", "chromium"]));
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync();
    }

    public async Task DisposeAsync()
    {
        if (_browser != null) await _browser.DisposeAsync();
        _playwright?.Dispose();
        _http.Dispose();
    }

    public Task<HttpResponseMessage> AskAsync(string address) => _http.GetAsync(address);

    public async Task<IBrowserContext> NewVisitorAsync()
    {
        var visitor = await _browser!.NewContextAsync(new BrowserNewContextOptions { BaseURL = _http.BaseAddress!.ToString() });
        await visitor.RouteAsync(IsFromOutside, asked => asked.AbortAsync());
        return visitor;
    }

    public static async Task UnlessItIsDownAsync(Func<Task> look)
    {
        for (var attempt = 1;; attempt++)
            try
            {
                await look();
                return;
            }
            catch (Exception) when (attempt < Tries)
            {
                await Task.Delay(BetweenTries);
            }
    }

    private bool IsFromOutside(string address)
    {
        var host = new Uri(address).Host;
        return host != _http.BaseAddress!.Host && !host.EndsWith(OurDomain, StringComparison.Ordinal);
    }

    private async Task WaitForTheNewBuildAsync()
    {
        var expected = Environment.GetEnvironmentVariable("EXPECTED_COMMIT") ?? "";
        var said = "";
        for (var until = DateTimeOffset.UtcNow + ARestartTakesAtMost; DateTimeOffset.UtcNow < until; await Task.Delay(BetweenLooks))
            try
            {
                var answer = await _http.GetAsync("/health");
                var words = await answer.Content.ReadAsStringAsync();
                said = $"{(int)answer.StatusCode} {words[..Math.Min(words.Length, AShortAnswer)]}";
                if (answer.IsSuccessStatusCode && JsonDocument.Parse(words).RootElement.GetProperty("commit").GetString()!.StartsWith(expected, StringComparison.Ordinal)) return;
            }
            catch (Exception gone) when (gone is HttpRequestException or TaskCanceledException or JsonException)
            {
                said = gone.Message;
            }

        Assert.Fail($"After {ARestartTakesAtMost.TotalMinutes} minutes the site isn't up on {(expected.Length > 0 ? expected : "any build")}. /health last said: {said}");
    }
}
