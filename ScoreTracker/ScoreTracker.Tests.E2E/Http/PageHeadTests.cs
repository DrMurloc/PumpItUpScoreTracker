using System.Net;
using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class PageHeadTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Site = "https://piuscores.arroweclip.se";
    private const string Bare = "PIU Scores";

    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private static readonly (string Address, string Title)[] Titles =
    [
        ("/Charts/phoenix/conflict/s20", "Conflict S20 | PIU Scores"),
        ("/Charts", "Song List and Charts — Phoenix | PIU Scores"),
        ("/TierLists", "Tier Lists — Phoenix | PIU Scores"),
        ("/TierLists/Single/20", "S20 Tier List — Phoenix | PIU Scores"),
        ("/WeeklyCharts", "Weekly Charts | PIU Scores"),
        ("/MixChanges", "Mix Changes: XX to Phoenix | PIU Scores"),
        ("/PumbilityCalculator", "PUMBILITY Calculator — Phoenix | PIU Scores"),
        ("/PhoenixCalculator", "Phoenix Score Calculator — Phoenix | PIU Scores"),
        ("/LifeCalculator", "Life Calculator | PIU Scores"),
        ("/ChartRandomizer", "Chart Randomizer | PIU Scores"),
        ("/MarchOfMurlocs", Bare),
        ("/MarchOfMurlocs/Rules", "March of Murlocs · How March of Murlocs works | PIU Scores"),
        ("/Leaderboards", "Leaderboards | PIU Scores"),
        ("/Leaderboards/Rankings", "Rankings — Leaderboards | PIU Scores"),
        ("/Leaderboards/Challenges", "Weekly & Daily — Leaderboards | PIU Scores"),
        ("/Leaderboards/Numbers", "By the Numbers — Leaderboards | PIU Scores"),
        ("/Leaderboards/HowItsCounted", "How It's Counted — Leaderboards | PIU Scores"),
        ("/Leaderboards/Numbers/Time", Bare),
        ("/Titles", Bare),
        ("/not-found", Bare),
        ("/this-route-does-not-exist", Bare)
    ];

    private HttpClient _visitor = null!;
    private Guid _chart;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _chart = await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _visitor = fixture.NewVisitor();
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "LIFECALC-003")]
    [Trait("Verifies", "SEO-001")]
    [Trait("Verifies", "SEO-002")]
    [Trait("Verifies", "SEO-019")]
    public async Task APagesFirstResponseHasItsTitleAndNoneOfTheRestWhereItHasNoHead()
    {
        await fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        await fixture.Seed.SeedNumberAsync(await fixture.Seed.SeedUserAsync("PLAYERONE"), "TimePlayed", 5_400);
        using var onPhoenix = fixture.NewVisitor(MixEnum.Phoenix);

        var heads = new List<(string, string, bool)>();
        foreach (var (address, _) in Titles)
        {
            using var answer = await onPhoenix.GetAsync(address);
            var html = WebUtility.HtmlDecode(await answer.Content.ReadAsStringAsync());
            heads.Add((address, Regex.Match(html, "<title>([^<]*)</title>", RegexOptions.None, AMoment).Groups[1].Value, html.Contains("property=\"og:title\"", StringComparison.Ordinal)));
        }

        Assert.Equal(Titles.Select(page => (page.Address, page.Title, page.Title != Bare)), heads);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-004")]
    [Trait("Verifies", "CPAGE-006")]
    [Trait("Verifies", "CPAGE-008")]
    [Trait("Verifies", "CURMIX-005")]
    [Trait("Verifies", "PAGE-002")]
    [Trait("Verifies", "SEO-001")]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-005")]
    [Trait("Verifies", "SEO-006")]
    [Trait("Verifies", "SEO-010")]
    public async Task AChartsPageIsWholeAtTheAddressItKeepsAndReadsPhoenix2sLevelOnAFirstVisit()
    {
        const string address = "/Charts/phoenix/conflict/s20";
        await fixture.Seed.SeedChartOnAnotherMixAsync(_chart, MixEnum.Phoenix2, 21);
        await fixture.Seed.SeedPhoenix2ScoresAsync([(await fixture.Seed.SeedUserAsync("PLAYERONE"), _chart, 985_000, false)]);

        var page = await _visitor.GetStringAsync(address);

        Assert.All(
        [
            "<title>Conflict S21 | PIU Scores</title>", "<h1 class=\"chart-hero-title\">Conflict S21</h1>", "aria-label=\"Mix: Phoenix 2\"",
            $"<link rel=\"canonical\" href=\"{Site}{address}\"", "100% pass rate over 1 score. ", "Difficulty, stats and leaderboard for Conflict S21 by ",
            "property=\"og:title\" content=\"Conflict S21\"", "property=\"og:image\"", "property=\"og:site_name\"", "name=\"twitter:card\"", "name=\"description\"",
            "application/ld+json", "BreadcrumbList", "data-nosnippet"
        ], words => Assert.Contains(words, page));
    }

    [Theory]
    [Trait("Verifies", "PAGE-002")]
    [Trait("Verifies", "PMBCALC-020")]
    [Trait("Verifies", "SEO-003")]
    [Trait("Verifies", "SEO-008")]
    [Trait("Verifies", "SEO-010")]
    [InlineData("/PumbilityCalculator/phoenix-2", "PUMBILITY Calculator — Phoenix 2", "data-pc-constants")]
    [InlineData("/PhoenixCalculator/phoenix-2", "Phoenix Score Calculator — Phoenix 2", "data-sc-constants")]
    public async Task ACalculatorArrivesWithItsHeadAndTheNumbersItsScriptReads(string address, string title, string numbers)
    {
        var page = await _visitor.ReadAsync(address);

        Assert.All([$"<title>{title} | PIU Scores</title>", $"rel=\"canonical\" href=\"{Site}{address}\"", "\"@type\":\"TechArticle\"", "BreadcrumbList", numbers],
            words => Assert.Contains(words, page));
    }

    [Theory]
    [Trait("Verifies", "LANG-006")]
    [Trait("Verifies", "SEO-010")]
    [Trait("Verifies", "SEO-011")]
    [Trait("Verifies", "SEO-012")]
    [Trait("Verifies", "WELCOME-001")]
    [Trait("Verifies", "WELCOME-002")]
    [Trait("Verifies", "WELCOME-012")]
    [InlineData("/Welcome", "en-US", "Pump It Up score tracker & tier lists</title>", "Sign in</h2>")]
    [InlineData("/Login", "es-CL", "Pump It Up</title>", "Iniciar sesión</h2>")]
    public async Task TheFrontDoorIsOnePageAtTwoAddressesInTheReadersLanguageAndNeedsNoLiveConnection(string address, string language, string title, string signIn)
    {
        _visitor.DefaultRequestHeaders.Add("Accept-Language", language);

        var page = await _visitor.ReadAsync(address);

        Assert.All(
        [
            "<title>PIU Scores ", title, signIn, "<body class=\"front-door\">", $"<link rel=\"canonical\" href=\"{Site}/Welcome\"",
            "\"@type\":\"WebSite\"", "\"name\":\"PIU Scores\"", "property=\"og:site_name\"", "data-nosnippet"
        ], words => Assert.Contains(words, page));
        Assert.Matches(@"href=""/css/front-door\.css\?v=[A-Za-z0-9_\-]+""", page);
        Assert.DoesNotContain("blazor", page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-001")]
    public async Task WhoeverIsNotSignedInIsSentFromTheFrontPageToTheFrontDoor()
    {
        using var answer = await _visitor.GetAsync("/");

        Assert.Equal((HttpStatusCode.Redirect, "/Welcome"), (answer.StatusCode, answer.Headers.Location?.OriginalString));
    }
}
