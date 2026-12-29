using System.Net;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class NonComponentEndpointTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private HttpClient _client = null!;
    private Guid _chartId;

    public NonComponentEndpointTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _chartId = await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _client = new HttpClient { BaseAddress = new Uri(_fixture.BaseUrl) };
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-003")]
    public async Task TheChartsApiIsStillTheApiAndNotTheApp()
    {
        var response = await _client.GetAsync("/api/charts?mix=Phoenix");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("data-panel=\"bar\"", body);
    }

    [Theory]
    [InlineData("/Charts", new[] { "ChartMix", "ChartScoringLevel" })]
    [InlineData("/Charts?LevelMin=20", new[] { "ChartMix" })]
    [Trait("Verifies", "CHARTS-025")]
    public async Task TheChartListsFirstResponseReadsChartsAndTheirOrderAndNoScoresOrSkillNumbers(string address,
        string[] reads)
    {
        var statements = await _fixture.Statements.During(async () =>
            Assert.Contains("Song List and Charts", await _client.GetStringAsync(address)));

        var heavy = new[] { "PhoenixRecord", "XXBestAttempt", "ChartSkillMetric", "TierListEntry" };
        Assert.DoesNotContain(statements, s => heavy.Any(table => s.Contains($"[{table}]")));
        Assert.All(reads, table => Assert.Contains(statements, s => s.Contains($"FROM [scores].[{table}]")));
    }

    [Fact]
    [Trait("Verifies", "APICONV-012")]
    public async Task SwaggerStillServes()
    {
        var response = await _client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    [Trait("Verifies", "SEO-013")]
    [Trait("Verifies", "SEO-014")]
    [Trait("Verifies", "SEO-015")]
    public async Task TheSitemapIsNamespaceValidXml()
    {
        var response = await _client.GetAsync("/sitemap.xml");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("application/xml", response.Content.Headers.ContentType?.ToString());

        var body = await response.Content.ReadAsStringAsync();
        Assert.StartsWith("<?xml", body);

        var document = XDocument.Parse(body);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        Assert.Equal(ns + "urlset", document.Root!.Name);
        Assert.All(document.Descendants(), element => Assert.Equal(ns, element.Name.Namespace));

        var urls = document.Descendants(ns + "loc").Select(loc => loc.Value).ToArray();
        Assert.Contains("https://piuscores.arroweclip.se/Welcome", urls);
        Assert.Contains("https://piuscores.arroweclip.se/Charts/phoenix/conflict/s20", urls);
    }

    [Theory]
    [InlineData("/this-route-does-not-exist")]
    [InlineData("/Charts/phoenix/no-such-song/s20")]
    [InlineData("/CommunityTools/Invite/step-stats")]
    [Trait("Verifies", "CPAGE-003")]
    [Trait("Verifies", "PAGE-009")]
    [Trait("Verifies", "PAGE-012")]
    [Trait("Verifies", "TOOLDIR-014")]
    public async Task AnAddressWithNothingBehindItAnswers404WithTheMissPage(string address)
    {
        await _fixture.Seed.SeedToggleAsync("CommunityToolsPages", "Live");

        var response = await _client.GetAsync(address);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("nf-miss", body);
        Assert.Contains("data-panel=\"bar\"", body);
    }

    [Fact]
    [Trait("Verifies", "SEO-016")]
    public async Task RobotsTxtKeepsCrawlersOffExactlyWhatIsNotContentAndPointsThemAtTheSitemap()
    {
        var response = await _client.GetAsync("/robots.txt");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(["/hangfire", "/api/", "/Dev/", "/Admin", "/Mix/Set", "/Components"],
            body.Split('\n').Where(line => line.StartsWith("Disallow: ", StringComparison.Ordinal)).Select(line => line["Disallow: ".Length..].Trim()));
        Assert.Contains("Sitemap: https://piuscores.arroweclip.se/sitemap.xml", body);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-005")]
    [Trait("Verifies", "WELCOME-006")]
    [Trait("Verifies", "WELCOME-007")]
    [Trait("Verifies", "WELCOME-008")]
    [Trait("Verifies", "WELCOME-016")]
    public async Task TheFrontDoorShowsTheLastCountAndItsCardsAndNothingInTheirPlaceBefore()
    {
        var before = await _client.GetStringAsync("/Welcome");
        Assert.Contains(">Players<", before);
        Assert.DoesNotContain("Scores tracked", before);
        Assert.DoesNotContain("Scores recorded, last", before);
        Assert.DoesNotContain("class=\"pulse\"", before);
        Assert.DoesNotContain("Gargoyle", before);

        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var count = new SqlCommand(
            "INSERT scores.LedgerCount (Id, PhoenixRecords, LegacyAttempts, Days, CountedAt) " +
            "VALUES (1, 1500000, 17000, @days, SYSDATETIMEOFFSET())", connection);
        count.Parameters.AddWithValue("@days", $"[{{\"Day\":\"{DateTime.UtcNow:yyyy-MM-dd}\",\"Count\":2345}}]");
        await count.ExecuteNonQueryAsync();
        var ranked = await _fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 21, "Single");
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", ranked, "Hard", 0, MixEnum.Phoenix2);
        var weekly = await _fixture.Seed.SeedPhoenix2ChartAsync("Napalm", 24, "Double");
        await _fixture.Seed.SeedWeeklyChartAsync(weekly, DateTimeOffset.UtcNow.AddDays(3), MixEnum.Phoenix2);

        var after = await _client.GetStringAsync("/Welcome");
        Assert.Contains(">1,517,000</div>", after);
        Assert.Contains("Scores recorded, last 1 days", after);
        Assert.Contains("<b>2,345</b>", after);
        Assert.Contains("From 1.5M&#x2B; scores", after);
        Assert.Contains("alt=\"Gargoyle\"", after);
        Assert.Contains("Napalm", after);
        Assert.Contains("difficulty/Phoenix2/d24.png", after);
    }

    [Theory]
    [InlineData("zz-ZZ")]
    [InlineData("de-DE,de;q=0.9")]
    [InlineData("zh-Hans-CN")]
    [InlineData("*")]
    [InlineData("")]
    [InlineData("---")]
    [InlineData("!!!;q=notanumber")]
    [InlineData("en-US;q=0.9,,,;;;")]
    [Trait("Verifies", "LANG-001")]
    [Trait("Verifies", "LANG-006")]
    public async Task AnUnplaceableAcceptLanguageStillRendersTheFrontDoor(string acceptLanguage)
    {
        var body = await GetFrontDoorWithLanguage(acceptLanguage);

        Assert.Contains(">Sign in<", body);
    }

    private async Task<string> GetFrontDoorWithLanguage(string acceptLanguage)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/Welcome");
        request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    [Trait("Verifies", "CPAGE-009")]
    public async Task AChartWithSiblingsRendersStaticallyWithoutThrowing()
    {
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 24, "Double");

        var response = await _client.GetAsync($"/Chart/{_chartId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("chart-hero-siblings", body);
    }

    [Fact]
    [Trait("Verifies", "JOBS-006")]
    public async Task TheHangfireDashboardDoesNotServeTheAppToAnonymous()
    {
        var response = await _client.GetAsync("/hangfire");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("data-panel=\"bar\"", body);
    }
}
