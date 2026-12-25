using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class LayoutContractTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public LayoutContractTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private Task SetMixCookieAsync(string mix)
    {
        return _browser.AddCookiesAsync(new[]
        {
            new Cookie { Name = "CurrentMix", Value = mix, Url = _fixture.BaseUrl }
        });
    }

    [Fact]
    [Trait("Verifies", "NAV-016")]
    public async Task TheRandomizerDockRegistersAndReachesTheShell()
    {
        await _page.GotoAsync("/ChartRandomizer");

        await Expect(_page.Locator("html.has-dock"))
            .ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".page-dock")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task TheRandomizerSettingsDrawerOpens()
    {
        await _page.GotoAsync("/ChartRandomizer");

        await _page.GetByText("Edit settings")
            .ClickAsync(new LocatorClickOptions { Timeout = 60_000 });

        await Expect(_page.Locator(".mud-drawer--open"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
    }

    [Theory]
    [InlineData("/LifeCalculator", "Life Calculator", "PIU Life Calculator",
        "What a miss actually costs you, and how much clean combo it takes to earn it back.")]
    [InlineData("/ChartRandomizer", "Chart Randomizer", "Chart Randomizer",
        "Draw random charts by type and level, then protect or veto what comes up.")]
    [Trait("Verifies", "SEO-019")]
    [Trait("Verifies", "SEO-001")]
    [Trait("Verifies", "LIFECALC-003")]
    public async Task AToolNamesItselfInItsFirstResponseAndOnlyOnceWhenItIsLive(string address, string title,
        string tabOnceLive, string description)
    {
        var first = await (await _page.GotoAsync(address))!.TextAsync();
        Assert.Contains($"<title>{title} | PIU Scores</title>", first);
        Assert.Contains($"property=\"og:description\" content=\"{description}\"", first);

        await Expect(_page).ToHaveTitleAsync(tabOnceLive, new PageAssertionsToHaveTitleOptions { Timeout = 60_000 });
        await Expect(_page.Locator("meta[name=description]")).ToHaveCountAsync(1);
        await Expect(_page.Locator("meta[name=description]")).ToHaveAttributeAsync("content", description);
        await Expect(_page.Locator("meta[property='og:title']")).ToHaveCountAsync(1);
        await Expect(_page.Locator("meta[property='og:title']")).ToHaveAttributeAsync("content", title);
    }

    [Fact]
    [Trait("Verifies", "NAV-004")]
    [Trait("Verifies", "LIFECALC-003")]
    public async Task ALegacyMixReachesThePageItAskedFor()
    {
        await SetMixCookieAsync("Prime");

        await _page.GotoAsync("/LifeCalculator");

        await Expect(_page).ToHaveURLAsync($"{_fixture.BaseUrl}/LifeCalculator",
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "CURMIX-005")]
    [Trait("Verifies", "CURMIX-007")]
    public async Task AnAnonymousMixCookieReachesPageContent()
    {
        await _fixture.Seed.SeedXXChartAsync("Love is a Danger Zone", 16, "Single");
        await SetMixCookieAsync("XX");

        await _page.GotoAsync("/Charts");

        await Expect(_page.GetByAltText("Love is a Danger Zone").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.GetByAltText("Conflict")).ToHaveCountAsync(0);
    }
}
