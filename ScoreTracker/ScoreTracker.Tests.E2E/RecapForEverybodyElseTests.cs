using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapForEverybodyElseTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string ADeck = """{ "facts": [], "hello": { "place": 1653, "isOnKeyboard": false } }""";

    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Recap2026", "Live");
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _browser = await fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "DECK-022")]
    [Trait("Verifies", "SIGNIN-008")]
    [Trait("Verifies", "Y26OTHER-017")]
    public async Task TheRecapsAddressLeadsAVisitorThroughSigningInToTheirOwn()
    {
        var (friend, player) = (await fixture.Seed.SeedUserAsync("PLAYERTWO"), await fixture.Seed.SeedUserAsync("PLAYERSEVENTEEN", false));
        await fixture.Seed.SeedRecapAsync(friend, ADeck);
        await fixture.Seed.SeedRecapAsync(player, ADeck);
        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync($"/Player/{friend}/Recap/2026");

        await _page.GetByRole(AriaRole.Link, new() { Name = "Sign in" }).Locator(".tall .c").ClickAsync();
        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Login?returnUrl=%2FRecap%2F2026");
        await fixture.SignInAsync(_page, player);
        await _page.GotoAsync("/Login?returnUrl=%2FRecap%2F2026");

        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Player/{player}/Recap/2026");
        await Expect(_page.Locator(".s.hello")).ToBeVisibleAsync();
    }
}
