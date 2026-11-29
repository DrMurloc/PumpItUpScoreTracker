using System.Net;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CultureResolutionTests : IAsyncLifetime
{
    private const string SpanishBrowser = "es-ES,es;q=0.9";
    private const string EnglishNav = "My Progress";
    private const string SpanishNav = "Mi progreso";

    private readonly E2EAppFixture _fixture;
    private HttpClientHandler _handler = null!;
    private HttpClient _client = null!;

    public CultureResolutionTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");

        _handler = new HttpClientHandler
        {
            CookieContainer = new CookieContainer(),
            UseCookies = true,
            AllowAutoRedirect = false
        };
        _client = new HttpClient(_handler) { BaseAddress = new Uri(_fixture.BaseUrl) };
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        _handler.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "LANG-002")]
    [Trait("Verifies", "LANG-004")]
    public async Task ASavedLanguageOutranksTheBrowser()
    {
        var userId = await _fixture.Seed.SeedUserAsync("CultureSaved");
        await _fixture.Seed.SeedCultureAsync(userId, "en-US");
        await SignInAsync(userId);

        var body = await GetAsync("/", SpanishBrowser);

        Assert.Contains(EnglishNav, body);
        Assert.DoesNotContain(SpanishNav, body);
    }

    [Fact]
    [Trait("Verifies", "LANG-002")]
    public async Task WithoutASavedLanguageTheBrowserStillDecides()
    {
        var userId = await _fixture.Seed.SeedUserAsync("CultureUnset");
        await SignInAsync(userId);

        var body = await GetAsync("/", SpanishBrowser);

        Assert.Contains(SpanishNav, body);
    }

    [Fact]
    [Trait("Verifies", "LANG-003")]
    [Trait("Verifies", "LANG-005")]
    public async Task AQueryStringPreviewWinsOnceAndIsNotWrittenDown()
    {
        var userId = await _fixture.Seed.SeedUserAsync("CulturePreview");
        await _fixture.Seed.SeedCultureAsync(userId, "en-US");
        await SignInAsync(userId);

        using var preview = await RequestAsync("/?culture=es-ES", SpanishBrowser);
        Assert.Contains(SpanishNav, await preview.Content.ReadAsStringAsync());

        var setCookies = preview.Headers.TryGetValues("Set-Cookie", out var values)
            ? values
            : Array.Empty<string>();
        Assert.DoesNotContain(setCookies, c => c.StartsWith(".AspNetCore.Culture", StringComparison.Ordinal));

        Assert.Contains(EnglishNav, await GetAsync("/", SpanishBrowser));
    }

    [Fact]
    [Trait("Verifies", "LANG-002")]
    public async Task ASavedLanguageOutranksACookieLeftBehind()
    {
        var userId = await _fixture.Seed.SeedUserAsync("CultureStaleCookie");
        await _fixture.Seed.SeedCultureAsync(userId, "en-US");
        await SignInAsync(userId);
        _handler.CookieContainer.Add(new Cookie(".AspNetCore.Culture", "c%3Des-ES%7Cuic%3Des-ES", "/",
            new Uri(_fixture.BaseUrl).Host));

        var body = await GetAsync("/", SpanishBrowser);

        Assert.Contains(EnglishNav, body);
    }

    [Fact]
    [Trait("Verifies", "LANG-007")]
    public async Task AutomaticHandsTheLanguageBackToTheBrowser()
    {
        var userId = await _fixture.Seed.SeedUserAsync("CultureAutomatic");
        await _fixture.Seed.SeedCultureAsync(userId, "en-US");
        await SignInAsync(userId);
        _handler.CookieContainer.Add(new Cookie(".AspNetCore.Culture", "c%3Den-US%7Cuic%3Den-US", "/",
            new Uri(_fixture.BaseUrl).Host));
        Assert.Contains(EnglishNav, await GetAsync("/", SpanishBrowser));

        await _fixture.Seed.ClearCultureAsync(userId);

        Assert.Contains(EnglishNav, await GetAsync("/", SpanishBrowser));

        using var cleared = await _client.GetAsync("/Culture/Clear?redirectUrl=%2F");
        Assert.Equal(HttpStatusCode.Redirect, cleared.StatusCode);
        Assert.Contains(cleared.Headers.TryGetValues("Set-Cookie", out var expiring)
            ? expiring
            : Array.Empty<string>(), c => c.StartsWith(".AspNetCore.Culture", StringComparison.Ordinal));

        Assert.Contains(SpanishNav, await GetAsync("/", SpanishBrowser));
    }

    private async Task SignInAsync(Guid userId)
    {
        using var form = new FormUrlEncodedContent(new[]
            { new KeyValuePair<string, string>("userId", userId.ToString()) });

        var response = await _client.PostAsync("/Login/Dev", form);

        Assert.True(response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found,
            $"Dev sign-in answered {response.StatusCode}");
    }

    private async Task<string> GetAsync(string path, string acceptLanguage)
    {
        using var response = await RequestAsync(path, acceptLanguage);
        return await response.Content.ReadAsStringAsync();
    }

    private async Task<HttpResponseMessage> RequestAsync(string path, string acceptLanguage)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return response;
    }
}
