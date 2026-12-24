using System.Net;
using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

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
        Assert.Contains("chart-hero-title", body);
        Assert.Contains("Conflict", body);
    }

    [Fact]
    [Trait("Verifies", "CURMIX-005")]
    [Trait("Verifies", "CPAGE-006")]
    public async Task AFirstVisitReadsPhoenix2sLevelAtTheAddressTheChartKeeps()
    {
        await _fixture.Seed.SeedChartOnAnotherMixAsync(_chartId, MixEnum.Phoenix2, 21);

        var firstVisit = await _client.GetStringAsync(Canonical);
        Assert.Contains("<title>Conflict S21 | PIU Scores</title>", firstVisit);
        Assert.Contains($"href=\"https://piuscores.arroweclip.se{Canonical}\"", firstVisit);
        Assert.Contains("mix-dot\"></i>Phoenix 2", firstVisit);

        await _client.GetAsync("/Mix/Set?mix=Phoenix&redirectUrl=/Welcome");
        var pickedPhoenix = await _client.GetStringAsync(Canonical);
        Assert.Contains("<title>Conflict S20 | PIU Scores</title>", pickedPhoenix);
        Assert.Contains("mix-dot\"></i>Phoenix", pickedPhoenix);
        Assert.DoesNotContain("mix-dot\"></i>Phoenix 2", pickedPhoenix);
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
        var response = await _client.GetAsync("/Charts/Phoenix/Conflict/S20");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(Canonical, response.Headers.Location?.OriginalString);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-002")]
    [Trait("Verifies", "CPAGE-004")]
    public async Task ARedirectOntoANonAsciiTitleCarriesAnEscapedLocationThatResolves()
    {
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
