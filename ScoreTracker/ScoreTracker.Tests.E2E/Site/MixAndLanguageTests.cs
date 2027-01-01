using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
public sealed class MixAndLanguageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    private ILocator Mix => _page.Locator("[data-panel=bar] [data-panel=mix]");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 22, "Double");
        _browser = await fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, await fixture.Seed.SeedUserAsync("NIGHTJAR"));
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Fact]
    [Trait("Verifies", "CURMIX-003")]
    [Trait("Verifies", "LANG-007")]
    public async Task TheMixAndTheLanguageAPlayerPicksAreThoseOfTheNextPageTooAndSoIsAVisitorsMix()
    {
        await _page.GotoAsync("/Charts");
        await Expect(_page.GetByAltText("Gargoyle").First).ToBeVisibleAsync();
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Sort by" }).ClickAsync();
        await _page.GetByText("BPM", new PageGetByTextOptions { Exact = true }).ClickAsync();
        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Charts?Sort=Bpm");
        await Mix.ClickAsync();
        await _page.Locator("[data-panel=bar] [data-panel=mixes]").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Phoenix", Exact = true }).ClickAsync();

        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Charts?Sort=Bpm");
        await Expect(_page.GetByAltText("Conflict").First).ToBeVisibleAsync();
        await Expect(_page.GetByAltText("Gargoyle")).ToHaveCountAsync(0);

        await _page.GotoAsync("/Account?open=language");
        await _page.Locator("#account-setting select").SelectOptionAsync(new SelectOptionValue { Label = "日本語" });
        await Expect(_page.Locator("html")).ToHaveAttributeAsync("lang", "ja");

        await _page.GotoAsync("/Charts");
        await Expect(_page.Locator("html")).ToHaveAttributeAsync("lang", "ja");
        await Expect(Mix).ToContainTextAsync("Phoenix");
        await Expect(_page.GetByAltText("Conflict").First).ToBeVisibleAsync();

        await using var visitor = await fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        var page = await visitor.NewPageAsync();
        await page.GotoAsync("/Charts");
        await Expect(page.GetByAltText("Conflict").First).ToBeVisibleAsync();
        await Expect(page.GetByAltText("Gargoyle")).ToHaveCountAsync(0);
    }
}
