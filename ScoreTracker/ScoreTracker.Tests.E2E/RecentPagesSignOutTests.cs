using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecentPagesSignOutTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Kept = "JSON.stringify(Object.keys(localStorage).sort())";
    private const string Another = "recent-pages:11111111-1111-1111-1111-111111111111";
    private const string PiuGameLogin = "piu.importCredential.v1";

    private static readonly LocatorAssertionsToBeVisibleOptions OnceConnected = new() { Timeout = 60_000 };
    private static readonly string OnlyTheRest = $"""["{PiuGameLogin}","{Another}","recent-pages:visitor"]""";

    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 22, "Double");
        await fixture.Seed.SeedToggleAsync("MenuPanel", "Live");
        _browser = await fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        await SignInWithSomethingKeptAsync(await fixture.Seed.SeedUserAsync("PLAYERONE"));
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SignInWithSomethingKeptAsync(Guid player)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            player.ToString());
        await _page.GotoAsync("/Titles");
        await _page.EvaluateAsync("keys => keys.forEach(key => localStorage.setItem(key, '{}'))", new[] { Another, "recent-pages:visitor", PiuGameLogin });
        Assert.Contains($"recent-pages:{player}", await _page.EvaluateAsync<string>(Kept));
    }

    private Task ExpectLoginAsync(IPage page)
    {
        return Expect(page).ToHaveURLAsync($"{fixture.BaseUrl}/Login", new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "SIGNIN-011")]
    public async Task LogoutTypedInTheAddressBarHereOrInAnotherTabEmptiesTheAccountsListAlone(bool isAnotherTab)
    {
        var tab = isAnotherTab ? await _browser.NewPageAsync() : _page;

        await tab.GotoAsync("/Logout");
        await ExpectLoginAsync(tab);

        Assert.Equal(OnlyTheRest, await _page.EvaluateAsync<string>(Kept));
        var html = await (await _page.APIRequest.GetAsync($"{fixture.BaseUrl}/Titles")).TextAsync();
        Assert.Contains("\"viewer\":null", System.Net.WebUtility.HtmlDecode(html));
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "DELDATA-013")]
    public async Task DeletingTheAccountEmptiesItsListThoughItsSignInHasEndedByThen()
    {
        await _page.GotoAsync("/Account/Data/Delete");
        var delete = _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Delete my account" });
        await Expect(delete).ToBeVisibleAsync(OnceConnected);
        await delete.ClickAsync();
        var dialog = _page.GetByRole(AriaRole.Dialog);
        await dialog.GetByLabel(new Regex("^Type ", RegexOptions.None, TimeSpan.FromSeconds(1))).FillAsync("PLAYERONE");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Delete my account" }).ClickAsync();

        await ExpectLoginAsync(_page);

        Assert.Equal(OnlyTheRest, await _page.EvaluateAsync<string>(Kept));
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "SIGNIN-011")]
    public async Task WithoutScriptsLogoutStillLeadsToLogin()
    {
        await using var browser = await _page.Context.Browser!.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = fixture.BaseUrl, JavaScriptEnabled = false, StorageState = await _browser.StorageStateAsync()
        });
        var page = await browser.NewPageAsync();

        await page.GotoAsync("/Logout", new PageGotoOptions { WaitUntil = WaitUntilState.Commit });

        await ExpectLoginAsync(page);
    }

    [Fact]
    [Trait("Verifies", "RECENT-005")]
    [Trait("Verifies", "TOGGLE-002")]
    public async Task AHiddenPagesNotFoundPageDoesNotSayWhichPageItIs()
    {
        var html = await (await _page.APIRequest.GetAsync($"{fixture.BaseUrl}/Leaderboards")).TextAsync();

        Assert.Contains("data-panel=\"bar\"", html);
        Assert.DoesNotContain("data-here", html);
    }
}
