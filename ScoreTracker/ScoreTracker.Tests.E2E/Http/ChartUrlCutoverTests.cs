using System.Net;
using System.Text.RegularExpressions;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class ChartUrlCutoverTests : IAsyncLifetime
{
    private const string EscapedCanonical = "/Charts/phoenix/allegro-pi%C3%B9-mosso/s19";

    private readonly E2EAppFixture _fixture;
    private HttpClient _client = null!;
    private Guid _chart;

    public ChartUrlCutoverTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _chart = await _fixture.Seed.SeedPhoenixChartAsync("Allegro Più Mosso", 19, "Single");
        _client = _fixture.NewVisitor();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "CPAGE-002")]
    [Trait("Verifies", "CPAGE-004")]
    public async Task ARedirectOntoANonAsciiTitleCarriesAnEscapedLocationThatResolves()
    {
        var response = await _client.GetAsync("/Charts/Phoenix/Allegro-Pi%C3%B9-Mosso/S19");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(EscapedCanonical, response.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync(EscapedCanonical)).StatusCode);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-005")]
    public async Task TheGuidPermalinkOfANonAsciiTitle301sToTheEscapedCanonical()
    {
        var response = await _client.GetAsync($"/Chart/{_chart}");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(EscapedCanonical, response.Headers.Location?.OriginalString);
    }

    [Fact]
    [Trait("Verifies", "CURMIX-003")]
    public async Task SwitchingMixOnANonAsciiTitleReturnsToTheEscapedPath()
    {
        var page = await (await _client.GetAsync(EscapedCanonical)).Content.ReadAsStringAsync();
        var link = Regex.Match(page, @"href=""(/Mix/Set\?mix=Phoenix2&amp;redirectUrl=[^""]+)""");
        Assert.True(link.Success, "The shell rendered no Phoenix 2 mix link.");

        var response = await _client.GetAsync(WebUtility.HtmlDecode(link.Groups[1].Value));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(EscapedCanonical, response.Headers.Location?.OriginalString);
    }
}
