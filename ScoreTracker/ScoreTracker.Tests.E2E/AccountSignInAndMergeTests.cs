using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountSignInAndMergeTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly TimeSpan Slow = TimeSpan.FromMilliseconds(100);

    private Relay _line = null!;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Sheet => _page.Locator("#account-setting");

    private ILocator Heading => Sheet.Locator("> .head h2");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");

        _line = new Relay(new Uri(fixture.BaseUrl));
        _browser = await fixture.NewBrowserContextAsync(new BrowserNewContextOptions { BaseURL = _line.Address.ToString(), ViewportSize = new ViewportSize { Width = 1280, Height = 900 } });
        _browser.SetDefaultTimeout(30_000);
        _page = await _browser.NewPageAsync();
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        await _line.DisposeAsync();
    }

    [Theory]
    [InlineData(390, 844, 750, 740)]
    [InlineData(390, 844, 844, 390)]
    [InlineData(750, 740, 390, 844)]
    [Trait("Verifies", "ACCOUNT-021")]
    [Trait("Verifies", "SIGNMETH-007")]
    public async Task APhoneTurnedWithThePiugameBoxOpenKeepsItAndEverythingTyped(int width, int height, int then, int thenHeight)
    {
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync("/Account?open=signin");
        _line.EachWay = Slow;
        var (box, isNarrow) = (_page.Locator("#account-piugame"), then < 700);
        await Sheet.Locator("[data-connect=PIUGAME]").ClickAsync();
        await box.Locator("input[name=username]").FillAsync("nightjar");
        await box.Locator("input[name=password]").FillAsync("horse");

        await _page.SetViewportSizeAsync(then, thenHeight);

        await box.Locator("input[name=username]").ClickAsync();
        await Expect(_page.Locator("#account-piugame:modal")).ToBeInViewportAsync();
        await Expect(box.Locator("input[name=username]")).ToHaveValueAsync("nightjar");
        await Expect(box.Locator("input[name=password]")).ToHaveValueAsync("horse");
        await box.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Cancel" }).ClickAsync();
        await Expect(box).ToBeHiddenAsync();
        await Expect(_page.Locator("#account-setting:modal")).ToHaveCountAsync(isNarrow ? 1 : 0);
        await Expect(Heading).ToBeInViewportAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("/Account\\?open=signin$", RegexOptions.None, TimeSpan.FromSeconds(1)));

        await Sheet.Locator("[data-connect=PIUGAME]").ClickAsync();
        await box.Locator("input[name=username]").ClickAsync();
        await Expect(box.Locator("input[name=username]")).ToHaveValueAsync("");
        await Expect(box.Locator("input[name=password]")).ToHaveValueAsync("");
        await _page.Keyboard.PressAsync("Escape");
        await Expect(box).ToBeHiddenAsync();
        if (!isNarrow) return;
        await Sheet.GetByLabel("Close").First.ClickAsync();
        await Expect(Sheet).ToBeHiddenAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("/Account$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Fact]
    [Trait("Verifies", "PAGE-006")]
    public async Task ALostLineIsSaidOnTopOfTheOpenSheetAndItsButtonCanBePressed()
    {
        var card = _page.Locator("#components-reconnect-modal");
        var asItWas = "body > #components-reconnect-modal:not([popover]) + #blazor-error-ui";
        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync("/Account?open=signin");
        await Sheet.Locator("[data-connect=PIUGAME]").WaitForAsync();
        await Expect(_page.Locator(asItWas)).ToHaveCountAsync(1);

        _line.Cut();
        await Expect(_page.Locator("#account-setting:modal > #components-reconnect-modal")).ToContainTextAsync("Reconnecting…");
        await card.GetByText("Reconnecting…").ClickAsync();
        await Expect(card).ToBeInViewportAsync();
        await Expect(Sheet.GetByLabel("Close").First).ToBeInViewportAsync();
        await Sheet.GetByLabel("Close").First.ClickAsync();
        await Expect(_page.Locator(asItWas)).ToHaveCountAsync(1);
        await Expect(card).ToBeVisibleAsync();
        _line.Restore();
        await Expect(card).ToBeHiddenAsync();

        await _page.Locator("[data-row=signin] .title").ClickAsync();
        await Sheet.Locator("[data-connect=PIUGAME]").ClickAsync();
        await _page.EvaluateAsync("() => { Blazor.reconnect = async () => { document.title = 'pressed'; return true; }; document.getElementById('components-reconnect-modal').className = 'components-reconnect-failed'; }");
        await Expect(_page.Locator("#account-piugame:modal > #components-reconnect-modal")).ToBeVisibleAsync();
        await card.GetByText("Try again").ClickAsync();
        await Expect(_page).ToHaveTitleAsync("pressed");
        await _page.EvaluateAsync("() => { document.getElementById('components-reconnect-modal').className = ''; }");
        await Expect(_page.Locator(asItWas)).ToHaveCountAsync(1);
    }
}
