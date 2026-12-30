using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
public sealed class AccountDeletionTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Leaving => _page.Locator(".ac-page .piu-notice");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        _browser = await fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        await _browser.AddInitScriptAsync(PressesFarApart.Script);
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, _player);
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Fact]
    [Trait("Verifies", "DELDATA-013")]
    [Trait("Verifies", "DELDATA-016")]
    [Trait("Verifies", "RECENT-011")]
    public async Task WhoeverAsksForTheirAccountToBeDeletedIsSignedOutAndHiddenAndCanStopItOnceTheySignInAgain()
    {
        await _page.GotoAsync("/Account?open=leave");
        await _page.GetByLabel("Type NIGHTJAR to confirm").FillAsync("nightjar");
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Delete my account" }).ClickAsync();

        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Login");
        await Expect(_page.Locator(".signin .leaving")).ToContainTextAsync("Your account is deleted on ");
        Assert.DoesNotContain(await _page.EvaluateAsync<string[]>("Object.keys(localStorage)"), key => key.Contains($"{_player}", StringComparison.Ordinal));
        Assert.Equal((1, false), await StandsAsync());

        await fixture.SignInAsync(_page, _player);
        await _page.GotoAsync("/Account");
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Not now" }).ClickAsync();
        await Expect(Leaving).ToContainTextAsync("Your account is scheduled for deletion on ");
        await Leaving.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Cancel deletion" }).ClickAsync();

        await Expect(Leaving).ToHaveCountAsync(0);
        Assert.Equal((0, true), await StandsAsync());
        await _page.ReloadAsync();
        await Expect(_page.Locator("[data-row=signin]")).ToBeVisibleAsync();
        await Expect(Leaving).ToHaveCountAsync(0);
    }

    private async Task<(int Pending, bool IsPublic)> StandsAsync()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var pending = await database.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[AccountDeletionRequest] WHERE [UserId] = {_player} AND [CancelledAt] IS NULL").SingleAsync();
        return (pending, await database.User.Where(user => user.Id == _player).Select(user => user.IsPublic).SingleAsync());
    }
}
