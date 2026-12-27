using System.Net;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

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

    [Theory]
    [InlineData("/Welcome")]
    [InlineData("/TierLists")]
    [Trait("Verifies", "PAGE-018")]
    [Trait("Verifies", "WELCOME-012")]
    public async Task ACopyInDevelopmentNeverReportsToClarity(string page)
    {
        var body = await _client.GetStringAsync(page);

        Assert.Contains("</html>", body);
        Assert.DoesNotContain("clarity.ms", body);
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

    [Fact]
    [Trait("Verifies", "PAGE-009")]
    public async Task UnknownRoutesAnswer404WithTheMissPage()
    {
        var response = await _client.GetAsync("/this-route-does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("nf-miss", body);
        Assert.Contains("data-panel=\"bar\"", body);
    }

    [Fact]
    [Trait("Verifies", "SEO-016")]
    public async Task RobotsTxtPointsCrawlersAtTheSitemap()
    {
        var response = await _client.GetAsync("/robots.txt");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Sitemap: https://piuscores.arroweclip.se/sitemap.xml", body);
    }

    [Fact]
    [Trait("Verifies", "SEO-016")]
    public async Task RobotsTxtKeepsCrawlersOffExactlyWhatIsNotContent()
    {
        var response = await _client.GetAsync("/robots.txt");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(["/hangfire", "/api/", "/Dev/", "/Admin", "/Mix/Set", "/Components"],
            body.Split('\n').Where(line => line.StartsWith("Disallow: ", StringComparison.Ordinal)).Select(line => line["Disallow: ".Length..].Trim()));
    }

    [Fact]
    [Trait("Verifies", "PAGE-002")]
    [Trait("Verifies", "SEO-001")]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-005")]
    [Trait("Verifies", "SEO-006")]
    [Trait("Verifies", "SEO-010")]
    public async Task TheChartPageServesItsHeadWithoutACircuit()
    {
        var user = await _fixture.Seed.SeedUserAsync("HeadFact");
        await _fixture.Seed.SeedPhoenixScoreAsync(user, _chartId, 985_000);

        var response = await _client.GetAsync($"/Chart/{_chartId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>Conflict S20 | PIU Scores</title>", body);
        Assert.Contains("name=\"description\"", body);
        Assert.Contains("100% pass rate over 1 score. Difficulty, stats and leaderboard for Conflict S20 by ", body);
        Assert.Contains("property=\"og:image\"", body);
        Assert.Contains("property=\"og:site_name\"", body);
        Assert.Contains("name=\"twitter:card\"", body);
        Assert.Contains("application/ld+json", body);
        Assert.Contains("BreadcrumbList", body);
        Assert.Contains("data-nosnippet", body);
    }

    [Fact]
    [Trait("Verifies", "PAGE-002")]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-008")]
    [Trait("Verifies", "SEO-010")]
    [Trait("Verifies", "PMBCALC-020")]
    public async Task ThePumbilityCalculatorServesItsFormulaTablesAndHeadWithoutACircuit()
    {
        var response = await _client.GetAsync("/PumbilityCalculator/phoenix-2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>PUMBILITY Calculator ", body);
        Assert.Contains("Phoenix 2 | PIU Scores</title>", body);
        Assert.Contains("rel=\"canonical\" href=\"https://piuscores.arroweclip.se/PumbilityCalculator/phoenix-2\"", body);
        Assert.Contains("\"@type\":\"TechArticle\"", body);
        Assert.Contains("BreadcrumbList", body);
        Assert.Contains("Base(level)", body);
        Assert.Contains("data-pc-type=\"Single\"", body);
        Assert.Contains("data-pc-type=\"Double\"", body);
        Assert.Contains("data-v=\"362.5\" data-l=\"24\" data-g=\"S\"", body);
        Assert.Contains("data-pc-constants", body);
        Assert.Contains("\"additive\":true", body);
        Assert.Contains("\"singlesUp\":true", body);
        Assert.Contains("pumbility-calculator", body);
    }

    [Theory]
    [InlineData("/PhoenixCalculator/phoenix-2", "Phoenix 2", "920,000")]
    [InlineData("/PhoenixCalculator/phoenix", "Phoenix", "900,000")]
    [Trait("Verifies", "PAGE-002")]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-008")]
    [Trait("Verifies", "SEO-010")]
    [Trait("Verifies", "PSCALC-006")]
    [Trait("Verifies", "PSCALC-024")]
    public async Task ThePhoenixScorePageServesItsFormulaLadderAndHeadWithoutACircuit(string path,
        string mixName, string aaFloor)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>Phoenix Score Calculator ", body);
        Assert.Contains($"{mixName} | PIU Scores</title>", body);
        Assert.Contains($"rel=\"canonical\" href=\"https://piuscores.arroweclip.se{path}\"", body);
        Assert.Contains("\"@type\":\"TechArticle\"", body);
        Assert.Contains("BreadcrumbList", body);
        Assert.Contains("1,000,000 ⌋", body);
        Assert.Contains(aaFloor, body);
        Assert.Contains("data-sc-calc", body);
        Assert.Contains("How many notes is a level?", body);
        Assert.DoesNotContain("What a grade looks like", body);
        Assert.DoesNotContain("What personal bests look like", body);
        Assert.Contains("data-sc-constants", body);
        Assert.Contains("\"floor\":920000", body);
        Assert.Contains("\"floor\":925000", body);
        Assert.Contains("phoenix-calculator", body);
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-005")]
    public async Task TheOldRatingCalculatorNameRedirectsPermanently()
    {
        using var handler = new HttpClientHandler { AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { BaseAddress = new Uri(_fixture.BaseUrl) };

        var response = await client.GetAsync("/RatingCalculator");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("/PumbilityCalculator", response.Headers.Location?.ToString());
    }

    [Fact]
    [Trait("Verifies", "SEO-010")]
    [Trait("Verifies", "SEO-011")]
    [Trait("Verifies", "SEO-012")]
    public async Task TheFrontDoorNamesTheSiteForSearchEngines()
    {
        var response = await _client.GetAsync("/Welcome");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>PIU Scores ", body);
        Assert.Contains("Pump It Up score tracker &amp; tier lists</title>", body);
        Assert.Contains("\"@type\":\"WebSite\"", body);
        Assert.Contains("\"name\":\"PIU Scores\"", body);
        Assert.Contains("property=\"og:site_name\"", body);
        Assert.Contains("data-nosnippet", body);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-005")]
    [Trait("Verifies", "WELCOME-006")]
    [Trait("Verifies", "WELCOME-016")]
    public async Task TheFrontDoorShowsTheLastCountAndNothingInItsPlaceBeforeTheFirst()
    {
        var before = await _client.GetStringAsync("/Welcome");
        Assert.Contains(">Players<", before);
        Assert.DoesNotContain("Scores tracked", before);
        Assert.DoesNotContain("Scores recorded, last", before);
        Assert.DoesNotContain("class=\"pulse\"", before);

        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var count = new SqlCommand(
            "INSERT scores.LedgerCount (Id, PhoenixRecords, LegacyAttempts, Days, CountedAt) " +
            "VALUES (1, 1500000, 17000, @days, SYSDATETIMEOFFSET())", connection);
        count.Parameters.AddWithValue("@days", $"[{{\"Day\":\"{DateTime.UtcNow:yyyy-MM-dd}\",\"Count\":2345}}]");
        await count.ExecuteNonQueryAsync();

        var after = await _client.GetStringAsync("/Welcome");
        Assert.Contains(">1,517,000</div>", after);
        Assert.Contains("Scores recorded, last 1 days", after);
        Assert.Contains("<b>2,345</b>", after);
        Assert.Contains("From 1.5M&#x2B; scores", after);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-007")]
    [Trait("Verifies", "WELCOME-008")]
    public async Task TheFrontDoorsCardsReadPhoenix2sPassListAndWeeklyBoard()
    {
        var gargoyle = await _fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 21, "Single");
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", gargoyle, "Hard", 0, MixEnum.Phoenix2);
        var napalm = await _fixture.Seed.SeedPhoenix2ChartAsync("Napalm", 24, "Double");
        await _fixture.Seed.SeedWeeklyChartAsync(napalm, DateTimeOffset.UtcNow.AddDays(3), MixEnum.Phoenix2);
        var onPhoenix = await _fixture.Seed.SeedPhoenixChartAsync("Bad Apple", 21, "Single");
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", onPhoenix, "Hard", 0);
        await _fixture.Seed.SeedWeeklyChartAsync(onPhoenix, DateTimeOffset.UtcNow.AddDays(3));

        var body = await _client.GetStringAsync("/Welcome");

        Assert.Contains("alt=\"Gargoyle\"", body);
        Assert.Contains("difficulty/Phoenix2/s21.png", body);
        Assert.Contains("difficulty/Phoenix2/d24.png", body);
        Assert.Contains("Napalm", body);
        Assert.DoesNotContain("Bad Apple", body);
    }

    [Theory]
    [InlineData("es-CL")]
    [InlineData("es-PE,es;q=0.9,en;q=0.8")]
    [InlineData("es")]
    [Trait("Verifies", "LANG-006")]
    [Trait("Verifies", "WELCOME-012")]
    public async Task TheFrontDoorSpeaksSpanishToSpanishBrowsersWeHaveNoCatalogueFor(string acceptLanguage)
    {
        var body = await GetFrontDoorWithLanguage(acceptLanguage);

        Assert.Contains("Iniciar sesi", body);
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
    [Trait("Verifies", "SEO-001")]
    [Trait("Verifies", "SEO-002")]
    public async Task UnmatchedRoutesFallBackToTheSiteTitle()
    {
        var response = await _client.GetAsync("/Titles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("<title>PIU Scores</title>", body);
        Assert.DoesNotContain("<title>Titles", body);
        Assert.DoesNotContain("property=\"og:image\"", body);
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
