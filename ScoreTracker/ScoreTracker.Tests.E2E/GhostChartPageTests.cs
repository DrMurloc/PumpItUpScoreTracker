using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class GhostChartPageTests : IAsyncLifetime
{
    private const string GhostPage = "/Charts/rise/galactic-terminus/s19";

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private readonly List<string> _pageErrors = new();

    public GhostChartPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedRiseChartAsync("Galactic Terminus", 18, "Single");
        await _fixture.Seed.SeedRiseChartAsync("Galactic Terminus", 20, "Single");
        await _fixture.Seed.SeedRiseChartAsync("Galactic Terminus", 19, "Single", isGhost: true);
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        _page.PageError += (_, error) => _pageErrors.Add(error);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    [Trait("Verifies", "GHOST-004")]
    public async Task AGhostChartsPageTakesAScoreAndLinksToNoOrdinaryChart()
    {
        var userId = await _fixture.Seed.SeedUserAsync("SkillUpper");
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            userId.ToString());
        await _page.GotoAsync("/Mix/Set?mix=Rise&redirectUrl=" + Uri.EscapeDataString(GhostPage));

        await Expect(_page.Locator(".chart-hero-title")).ToHaveTextAsync("Galactic Terminus S19");
        await Expect(_page.Locator(".chart-hero-siblings")).ToHaveCountAsync(0);

        var edit = _page.Locator(".chart-record-edit");
        await Expect(edit).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await edit.ClickAsync();
        await _page.Locator(".chart-record input").First.FillAsync("962000");
        await _page.Locator(".chart-record .qr-save-btn").ClickAsync();

        await Expect(_page.Locator(".chart-record-score")).ToContainTextAsync("962,000",
            new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await _page.ReloadAsync();
        await Expect(_page.Locator(".chart-record-score")).ToContainTextAsync("962,000",
            new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        Assert.Empty(_pageErrors);
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    public async Task AnOrdinaryChartsPageLinksToItsOwnSongOnly()
    {
        await _page.GotoAsync("/Charts/rise/galactic-terminus/s18");

        await Expect(_page.Locator(".chart-hero-siblings a")).ToHaveCountAsync(1);
        await Expect(_page.Locator(".chart-hero-siblings a")).ToHaveAttributeAsync("href",
            "/Charts/rise/galactic-terminus/s20");
    }

    [Theory]
    [InlineData("/Charts/rise/conflict/hd21", "Conflict HD21", "/Charts/phoenix-2/conflict/hd18")]
    [InlineData("/Charts/phoenix-2/conflict/s20", "Conflict S20", "/Charts/phoenix-2/conflict/d24")]
    [Trait("Verifies", "GHOST-003")]
    [Trait("Verifies", "CPAGE-009")]
    public async Task WhereOneSongHoldsBothKindsAPageLinksToItsOwnKindOnly(string page, string heading, string onlyLink)
    {
        await SeedConflictOnPhoenix2WithRisesHalfDoubles();

        await _page.GotoAsync("/Mix/Set?mix=Phoenix2&redirectUrl=" + Uri.EscapeDataString(page));

        await Expect(_page.Locator(".chart-hero-title")).ToHaveTextAsync(heading);
        await Expect(_page.Locator(".chart-hero-siblings a")).ToHaveCountAsync(1);
        await Expect(_page.Locator(".chart-hero-siblings a")).ToHaveAttributeAsync("href", onlyLink);
    }

    private async Task SeedConflictOnPhoenix2WithRisesHalfDoubles()
    {
        var single = await _fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await _fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 24, "Double");
        await _fixture.Seed.SeedRiseChartAsync("Conflict", 21, "HalfDouble");
        await _fixture.Seed.SeedRiseChartAsync("Conflict", 18, "HalfDouble");
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE c SET [SongId] = (SELECT [SongId] FROM [scores].[Chart] WHERE [Id] = {single})
            FROM [scores].[Chart] c JOIN [scores].[Song] s ON s.[Id] = c.[SongId] WHERE s.[Name] = 'Conflict';
            INSERT INTO [scores].[ChartMix] ([Id], [ChartId], [MixId], [Level], [IsGhost])
            SELECT NEWID(), r.[ChartId], {E2ESeedData.Phoenix2MixId}, r.[Level], 1
            FROM [scores].[ChartMix] r JOIN [scores].[Chart] c ON c.[Id] = r.[ChartId]
            WHERE r.[MixId] = {E2ESeedData.RiseMixId} AND c.[Type] = 'HalfDouble';
            """);
    }
}
