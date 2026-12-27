using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class StaticAssetCacheTests : IAsyncLifetime
{
    private static readonly Regex HashedSiteCss = new(@"css/site\.[a-z0-9]+\.css", RegexOptions.Compiled);
    private static readonly Regex HashedChartsCss = new(@"css/charts\.[a-z0-9]+\.css", RegexOptions.Compiled);
    private static readonly Regex HashedMenuJs = new(@"js/shell-panel\.[a-z0-9]+\.js", RegexOptions.Compiled);
    private static readonly Regex VersionedFrontDoorCss =
        new(@"css/front-door\.css\?v=[A-Za-z0-9_\-]+", RegexOptions.Compiled);
    private static readonly Regex HashedHelpersJs = new(@"js/helpers\.[a-z0-9]+\.js", RegexOptions.Compiled);

    private readonly E2EAppFixture _fixture;
    private HttpClient _client = null!;

    public StaticAssetCacheTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _client = new HttpClient { BaseAddress = new Uri(_fixture.BaseUrl) };
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task TheShellAsksForContentHashedCssAndJs()
    {
        var html = await _client.GetStringAsync("/TierLists");

        Assert.Matches(HashedSiteCss, html);
        Assert.Matches(HashedChartsCss, html);
        Assert.Matches(HashedMenuJs, html);
        Assert.DoesNotContain("\"/css/site.css\"", html);
        Assert.DoesNotContain("shell-panel.js?v=", html);
    }

    [Fact]
    public async Task TheFrontDoorVersionsItsStylesheet()
    {
        var response = await _client.GetAsync("/Welcome");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var link = Regex.Match(html, "<link[^>]*front-door[^>]*>").Value;
        Assert.True(VersionedFrontDoorCss.IsMatch(link),
            $"The front door's stylesheet shipped as '{link}' (served from {response.RequestMessage?.RequestUri}) — it needs a version, or a browser keeps the previous release's copy.");
    }

    [Fact]
    public async Task BothTheHashedAndPlainNamesServeAndThePlainOneRevalidates()
    {
        var html = await _client.GetStringAsync("/TierLists");
        var hashed = HashedSiteCss.Match(html).Value;

        var hashedResponse = await _client.GetAsync($"/{hashed}");
        Assert.Equal(HttpStatusCode.OK, hashedResponse.StatusCode);

        var plainResponse = await _client.GetAsync("/css/site.css");
        Assert.Equal(HttpStatusCode.OK, plainResponse.StatusCode);
        Assert.True(plainResponse.Headers.CacheControl?.NoCache,
            $"/css/site.css came back with Cache-Control: {plainResponse.Headers.CacheControl?.ToString() ?? "(none)"} — assets reached by their plain name have to revalidate, or a stale font or image outlives the release that changed it.");
        Assert.NotNull(plainResponse.Headers.ETag);
    }

    [Fact]
    public void TheManifestCachesHashedNamesForeverAndPlainNamesNotAtAll()
    {
        var manifest = Path.Combine(AppContext.BaseDirectory, "ScoreTracker.Web.staticwebassets.endpoints.json");
        Assert.True(File.Exists(manifest),
            $"No asset manifest at {manifest} — MapStaticAssets has nothing to serve from and @Assets falls back to unhashed paths.");

        using var document = JsonDocument.Parse(File.ReadAllText(manifest));
        var routes = document.RootElement.GetProperty("Endpoints").EnumerateArray()
            .Select(e => (Route: e.GetProperty("Route").GetString()!, CacheControl: CacheControlOf(e)))
            .ToArray();

        var hashed = routes.Where(r => Regex.IsMatch(r.Route, @"^css/site\.[a-z0-9]+\.css$")).ToArray();
        Assert.NotEmpty(hashed);
        Assert.All(hashed, r => Assert.Equal("max-age=31536000, immutable", r.CacheControl));

        var plain = routes.Where(r => r.Route == "css/site.css").ToArray();
        Assert.NotEmpty(plain);
        Assert.All(plain, r => Assert.Equal("no-cache", r.CacheControl));
    }

    private static string? CacheControlOf(JsonElement endpoint)
    {
        foreach (var header in endpoint.GetProperty("ResponseHeaders").EnumerateArray())
            if (header.GetProperty("Name").GetString() == "Cache-Control")
                return header.GetProperty("Value").GetString();
        return null;
    }

    [Fact]
    public async Task TheImportMapRedirectsTheRuntimeModuleImports()
    {
        var html = await _client.GetStringAsync("/TierLists");

        Assert.Contains("importmap", html);
        Assert.Matches(HashedHelpersJs, html);
    }
}
