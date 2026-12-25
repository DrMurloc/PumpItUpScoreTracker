using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class MenuImportTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly LocatorAssertionsToBeVisibleOptions Soon = new() { Timeout = 60_000 };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    private ILocator Import => _page.Locator("[data-panel=panel] [data-panel=import]");

    private ILocator ImportScores => Import.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import Scores", Exact = true });

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedSnapshotCatalogAsync();
        await fixture.Seed.SeedToggleAsync("MenuPanel", "Live");
        _browser = await fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        await PiuGameLoginFlow.LogInAsNewUserAsync(_page, "Phoenix");
        await RememberThePasswordAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task RememberThePasswordAsync()
    {
        await _page.GotoAsync("/UploadPhoenixScores");
        await FillAsync("main input[name=username]", PiuGameLoginFlow.Username);
        await FillAsync("main input[name=password]", PiuGameLoginFlow.Password);
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Remember my password on this device" }).ClickAsync();
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "I understand — remember it" }).ClickAsync();
        await Expect(_page.Locator("main").GetByText("Saved on this device")).ToBeVisibleAsync(Soon);

        async Task FillAsync(string field, string text)
        {
            await _page.Locator(field).FillAsync(text, new LocatorFillOptions { Timeout = 60_000 });
            await _page.Locator(field).BlurAsync();
        }
    }

    private async Task OpenThePanelOnAsync(string address)
    {
        await _page.GotoAsync(address);
        await _page.Keyboard.PressAsync("Control+K");
    }

    private void TheSiteTakesItsTime()
    {
        fixture.PiuGame.Given(Request.Create().WithPath("/my_page/my_best_score.php").UsingGet()).AtPriority(-1)
            .RespondWith(Response.Create().WithDelay(TimeSpan.FromSeconds(5)).WithStatusCode(200)
                .WithHeader("Content-Type", "text/html; charset=utf-8")
                .WithBodyFromFile(Path.Combine(AppContext.BaseDirectory, "PiuGame", "Fixtures", "BestScores_SinglePage.html")));
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-003")]
    [Trait("Verifies", "MENUIMP-011")]
    [Trait("Verifies", "MENUIMP-012")]
    [Trait("Verifies", "IMPORT-012")]
    public async Task OnePressImportsFromAnyPageAndTheWidgetAndTheNextPageShowIt()
    {
        TheSiteTakesItsTime();
        await _page.GotoAsync("/");
        var widget = _page.Locator(".dash-cell", new PageLocatorOptions { HasText = "Saved credentials loaded" });
        await Expect(widget).ToBeVisibleAsync(Soon);
        await _page.Keyboard.PressAsync("Control+K");
        await Expect(ImportScores).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = 60_000 });

        await ImportScores.ClickAsync();

        await Expect(Import).ToContainTextAsync("You can leave this page.");
        await Expect(_page.Locator(".import-progress")).ToContainTextAsync("You can leave this page.");
        await Expect(_page.Locator("[data-panel=importing]")).ToBeVisibleAsync(Soon);
        await OpenThePanelOnAsync("/About");
        await Expect(Import).ToContainTextAsync("Import complete", new LocatorAssertionsToContainTextOptions { Timeout = 120_000 });
        await Expect(_page.Locator("[data-panel=importing]")).ToBeHiddenAsync();
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Contains(1_000_000, await database.Database.SqlQuery<int>($"SELECT Score AS [Value] FROM scores.PhoenixRecord WHERE Score IS NOT NULL").ToArrayAsync());
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-010")]
    [Trait("Verifies", "IMPORT-009")]
    public async Task APasswordTheSiteRefusesStartsNothingAndTheNextPressNeedNotWait()
    {
        fixture.PiuGame.Reset();
        fixture.PiuGame.MapPiuGameInvalidLogin();
        await OpenThePanelOnAsync("/About");
        await ImportScores.ClickAsync(new LocatorClickOptions { Timeout = 60_000 });

        await Expect(Import.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Invalid username or password.", new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(0, await database.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM scores.ImportResult").SingleAsync());
        fixture.PiuGame.Reset();
        fixture.PiuGame.MapPiuGameSite();
        await Import.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Close" }).ClickAsync();
        await ImportScores.ClickAsync();

        await Expect(Import).ToContainTextAsync("Import complete", new LocatorAssertionsToContainTextOptions { Timeout = 120_000 });
    }
}
