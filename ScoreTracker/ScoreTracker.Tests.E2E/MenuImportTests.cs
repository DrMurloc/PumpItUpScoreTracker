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
    private const float OnceConnected = 60_000;
    private const float OnceImported = 120_000;

    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    private ILocator Import => _page.Locator("[data-panel=panel] [data-panel=import]");

    private ILocator ImportScores => Import.Locator("[data-panel=import-now]").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import Scores", Exact = true });

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedSnapshotCatalogAsync();
        await fixture.Seed.SeedToggleAsync("MenuPanel", "Live");
        _browser = await fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        await PiuGameLoginFlow.LogInAsNewUserAsync(_page, "Phoenix");
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task OpenTheFormAsync()
    {
        await _page.Keyboard.PressAsync("Control+K");
        await Expect(ImportScores).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = OnceConnected });
        await ImportScores.ClickAsync();
        await Import.GetByLabel("PIUGame.com Username").FillAsync(PiuGameLoginFlow.Username);
    }

    private Task<string?> SavedLoginAsync()
    {
        return _page.EvaluateAsync<string?>("localStorage.getItem('piu.importCredential.v1')");
    }

    private Task ExpectAsync(string words, float timeout = OnceConnected)
    {
        return Expect(Import).ToContainTextAsync(words, new LocatorAssertionsToContainTextOptions { Timeout = timeout });
    }

    private void TheSiteTakesItsTime()
    {
        fixture.PiuGame.Given(Request.Create().WithPath("/my_page/my_best_score.php").UsingGet()).AtPriority(-1)
            .RespondWith(Response.Create().WithDelay(TimeSpan.FromSeconds(5)).WithStatusCode(200)
                .WithHeader("Content-Type", "text/html; charset=utf-8")
                .WithBodyFromFile(Path.Combine(AppContext.BaseDirectory, "PiuGame", "Fixtures", "BestScores_SinglePage.html")));
    }

    private async Task<int[]> NumbersAsync(FormattableString sql)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Database.SqlQuery<int>(sql).ToArrayAsync();
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-003")]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "MENUIMP-011")]
    [Trait("Verifies", "IMPORT-012")]
    public async Task TypedOnceItImportsAndTheWidgetAndTheNextPageShowItAndTheDeviceRemembers()
    {
        TheSiteTakesItsTime();
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Create" }).ClickAsync(new LocatorClickOptions { Timeout = OnceConnected });
        await Expect(_page.Locator(".import-typed")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = OnceConnected });
        await OpenTheFormAsync();
        await Import.GetByLabel("PIUGame.com Password").FillAsync(PiuGameLoginFlow.Password);
        await Import.GetByRole(AriaRole.Checkbox).ClickAsync();
        await Import.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "I understand — remember it" }).ClickAsync();
        await Expect(Import.GetByRole(AriaRole.Checkbox)).ToBeCheckedAsync();
        Assert.Null(await SavedLoginAsync());

        await ImportScores.ClickAsync();

        await ExpectAsync("You can leave this page.");
        await Expect(_page.Locator(".import-progress")).ToContainTextAsync("You can leave this page.");
        await Expect(_page.Locator("[data-panel=importing]")).ToBeVisibleAsync();
        await _page.WaitForFunctionAsync("localStorage.getItem('piu.importCredential.v1') !== null");
        Assert.DoesNotContain(PiuGameLoginFlow.Password, await SavedLoginAsync());
        await _page.GotoAsync("/About");
        await _page.Keyboard.PressAsync("Control+K");
        await ExpectAsync("Import complete", OnceImported);
        await Expect(_page.Locator("[data-panel=importing]")).ToBeHiddenAsync();
        Assert.Contains(1_000_000, await NumbersAsync($"SELECT Score AS [Value] FROM scores.PhoenixRecord WHERE Score IS NOT NULL"));
        await _page.GotoAsync("/PhoenixCalculator");
        await _page.Keyboard.PressAsync("Control+K");
        await ExpectAsync("Saved on this device");
    }

    [Fact]
    [Trait("Verifies", "MENUIMP-009")]
    [Trait("Verifies", "MENUIMP-010")]
    [Trait("Verifies", "IMPORT-009")]
    public async Task AMistypedPasswordStartsNothingAndTheRightOneNeedNotWait()
    {
        fixture.PiuGame.Reset();
        fixture.PiuGame.MapPiuGameInvalidLogin();
        await _page.GotoAsync("/About");
        await OpenTheFormAsync();
        var password = Import.GetByLabel("PIUGame.com Password");
        await password.FillAsync("mistyped");
        await password.PressAsync("Enter");

        await Expect(Import.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Invalid username or password.", new LocatorAssertionsToHaveTextOptions { Timeout = OnceConnected });
        await Expect(password).ToHaveValueAsync("mistyped");
        Assert.Equal(0, (await NumbersAsync($"SELECT COUNT(*) AS [Value] FROM scores.ImportResult")).Single());
        fixture.PiuGame.Reset();
        fixture.PiuGame.MapPiuGameSite();
        await password.FillAsync(PiuGameLoginFlow.Password);
        await password.PressAsync("Enter");

        await ExpectAsync("Import complete", OnceImported);
        Assert.Null(await SavedLoginAsync());
    }
}
