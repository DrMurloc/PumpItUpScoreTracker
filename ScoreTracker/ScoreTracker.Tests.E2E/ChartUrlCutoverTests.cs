using System.Net;
using System.Text.RegularExpressions;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

/// <summary>
///     The chart-page URL cutover (docs/design/chart-details-overhaul.md): pretty vanity URLs
///     serve real HTML, the GUID permalink and its legacy aliases 301 to canonical forever,
///     and a non-canonical slug (here, the wrong casing) 301s to the one lowercase URL. These
///     run through the real host with auto-redirect OFF, so each 301 is asserted directly —
///     the redirect status is the SEO signal, and a static component that 302'd instead would
///     silently fail to consolidate.
/// </summary>
[Collection("E2E")]
public sealed class ChartUrlCutoverTests : IAsyncLifetime
{
    private const string Canonical = "/Charts/phoenix/conflict/s20";
    private const string EscapedCanonical = "/Charts/phoenix/allegro-pi%C3%B9-mosso/s19";

    private readonly E2EAppFixture _fixture;
    private HttpClient _client = null!;
    private Guid _chartId;

    public ChartUrlCutoverTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _chartId = await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        // Auto-redirect off: assert the 301 itself, not where it lands.
        _client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = new Uri(_fixture.BaseUrl)
        };
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "PAGE-002")]
    [Trait("Verifies", "CPAGE-004")]
    [Trait("Verifies", "CPAGE-008")]
    public async Task TheCanonicalVanityUrlServesRealHtmlPreCircuit()
    {
        var response = await _client.GetAsync(Canonical);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        // The hero rendered server-side — the song is an <h1>, before any circuit.
        Assert.Contains("chart-hero-title", body);
        Assert.Contains("Conflict", body);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-005")]
    public async Task TheGuidPermalink301sToCanonical()
    {
        var response = await _client.GetAsync($"/Chart/{_chartId}");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(Canonical, response.Headers.Location?.OriginalString);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-003")]
    public async Task RetiredRouteAliases301ToTheCatalog()
    {
        // /StepArtists was a whole page (charts grouped under one panel per step artist);
        // the catalog filters by step artist instead, so the old URL consolidates into it.
        foreach (var alias in new[] { "/Chart", "/Record", "/StepArtists" })
        {
            var response = await _client.GetAsync(alias);
            Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
            Assert.Equal("/Charts", response.Headers.Location?.OriginalString);
        }
    }

    [Fact]
    [Trait("Verifies", "CPAGE-004")]
    public async Task ANonCanonicalCasing301sToTheLowercaseCanonical()
    {
        // The page issues this one itself (a historical/stale slug shares the canonical
        // route's shape, so it can't live in the permalink controller) — the proof that a
        // static SSR page can emit a real 301, not a 302.
        var response = await _client.GetAsync("/Charts/Phoenix/Conflict/S20");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(Canonical, response.Headers.Location?.OriginalString);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-002")]
    [Trait("Verifies", "CPAGE-004")]
    public async Task ARedirectOntoANonAsciiTitleCarriesAnEscapedLocationThatResolves()
    {
        // Slugs keep unicode, so the Location header has to carry the path percent-encoded — a raw
        // "più" reached the browser mangled, and the redirect it followed matched no chart.
        await _fixture.Seed.SeedPhoenixChartAsync("Allegro Più Mosso", 19, "Single");

        var response = await _client.GetAsync("/Charts/Phoenix/Allegro-Pi%C3%B9-Mosso/S19");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(EscapedCanonical, response.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync(EscapedCanonical)).StatusCode);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-005")]
    public async Task TheGuidPermalinkOfANonAsciiTitle301sToTheEscapedCanonical()
    {
        var chartId = await _fixture.Seed.SeedPhoenixChartAsync("Allegro Più Mosso", 19, "Single");

        var response = await _client.GetAsync($"/Chart/{chartId}");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(EscapedCanonical, response.Headers.Location?.OriginalString);
    }

    [Fact]
    [Trait("Verifies", "CURMIX-003")]
    public async Task SwitchingMixOnANonAsciiTitleReturnsToTheEscapedPath()
    {
        // The mix switcher sends you back through /Mix/Set's LocalRedirect, so the shell has to hand it
        // the encoded path: a decoded "più" came back out of the redirect mangled, and the page 404'd.
        await _fixture.Seed.SeedPhoenixChartAsync("Allegro Più Mosso", 19, "Single");

        var page = await (await _client.GetAsync(EscapedCanonical)).Content.ReadAsStringAsync();
        var link = Regex.Match(page, @"href=""(/Mix/Set\?mix=Phoenix2&amp;redirectUrl=[^""]+)""");
        Assert.True(link.Success, "The shell rendered no Phoenix 2 mix link.");

        var response = await _client.GetAsync(WebUtility.HtmlDecode(link.Groups[1].Value));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(EscapedCanonical, response.Headers.Location?.OriginalString);
    }

    [Fact]
    [Trait("Verifies", "PAGE-012")]
    [Trait("Verifies", "CPAGE-003")]
    public async Task AnUnknownChartTripleAnswers404()
    {
        var response = await _client.GetAsync("/Charts/phoenix/no-such-song/s20");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
