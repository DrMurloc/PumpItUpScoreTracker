using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CommunityToolsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int TooSoonToAnswer = 500;

    private static readonly LocatorAssertionsToBeVisibleOptions Patiently = new() { Timeout = 60_000 };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.CommunityToolsPages), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedToolsReadingEverybodyAsync(_player, "Arrow Count", "Combo Coach", "Rival Tally", "Set Planner", "Step Stats", "Stream Overlay", "Session Mirror");
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"""
            UPDATE [scores].[Tool] SET [AcceptsAllToolsShare] = 0 WHERE [Name] IN ('Stream Overlay', 'Session Mirror');
            UPDATE [scores].[Tool] SET [WebhookMode] = 'PiuGameSession' WHERE [Name] = 'Session Mirror';
            """);
        _browser = await fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task OpenAsync(int width, int height)
    {
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
        await _page.GotoAsync("/CommunityTools");
        await Expect(Row("Set Planner")).ToBeVisibleAsync(Patiently);
        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("5 tools can read your scores");
    }

    private ILocator Row(string tool) => _page.Locator($".piu-listrow:has(.title:has-text('{tool}'))");

    private ILocator Under(string title) => _page.Locator(".piu-panel").Filter(new LocatorFilterOptions { Has = _page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = title, Exact = true }) });

    private async Task<(int Blocked, int Connected)> InTheDatabase()
    {
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        var blocked = await context.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[ToolBlock] WHERE [UserId] = {_player}").SingleAsync();
        var connected = await context.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[ToolShare] WHERE [UserId] = {_player} AND [RevokedAt] IS NULL").SingleAsync();
        return (blocked, connected);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-010")]
    [Trait("Verifies", "TOOLDIR-019")]
    public async Task OnAPhoneAToolThatWasJustConnectedStandsOpenInViewWithTheFocusOnIt()
    {
        await OpenAsync(390, 844);

        await Row("Stream Overlay").Locator("[data-ask]").ClickAsync();
        await _page.EvaluateAsync("() => { window.asked = performance.now(); }");
        await _page.WaitForFunctionAsync("soon => performance.now() - window.asked > soon", TooSoonToAnswer);
        await Row("Stream Overlay").Locator("[data-yes]").ClickAsync();

        var title = Under("You connected").Locator(".piu-listrow .title");
        await Expect(title).ToBeFocusedAsync();
        await Expect(title).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(title).ToBeInViewportAsync();
        await Expect(Row("Stream Overlay")).ToContainTextAsync("You connected it yourself on");
        Assert.Equal((0, 1), await InTheDatabase());
    }
}
