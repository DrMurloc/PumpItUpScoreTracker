using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CommunityToolsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int TooSoonToAnswer = 400;

    private static readonly LocatorAssertionsToBeVisibleOptions Patiently = new() { Timeout = 60_000 };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Message => _page.Locator(".piu-toast:not([data-gone])");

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
        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("5 tools can read your scores", new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
    }

    private ILocator Row(string tool) => _page.Locator(".piu-listrow").Filter(new LocatorFilterOptions { HasText = $"{tool} by" });

    private ILocator Under(string title) => _page.Locator(".piu-panel").Filter(new LocatorFilterOptions { Has = _page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = title, Exact = true }) });

    private async Task<(float X, float Y)> SwitchOf(string tool)
    {
        var box = await Row(tool).Locator(".piu-lineend input").BoundingBoxAsync();
        return (box!.X + box.Width / 2, box.Y + box.Height / 2);
    }

    private async Task<(int Blocked, int Connected)> InTheDatabase()
    {
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        var blocked = await context.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[ToolBlock] WHERE [UserId] = {_player}").SingleAsync();
        var connected = await context.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[ToolShare] WHERE [UserId] = {_player} AND [RevokedAt] IS NULL").SingleAsync();
        return (blocked, connected);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    [Trait("Verifies", "WIRE-003")]
    public async Task ThreeSwitchedOffInOnePullAreOneMessageAndUndoLeavesThemAsTheyWere()
    {
        await OpenAsync(1280, 820);
        var (from, to) = (await SwitchOf("Combo Coach"), await SwitchOf("Set Planner"));

        await _page.Mouse.MoveAsync(from.X, from.Y);
        await _page.Mouse.DownAsync();
        await _page.Mouse.MoveAsync(to.X, to.Y, new MouseMoveOptions { Steps = 8 });
        await _page.Mouse.UpAsync();

        await Expect(Message).ToContainTextAsync("3 tools can no longer read your scores");
        await Expect(Message).ToHaveCountAsync(1);
        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("2 tools can read your scores");
        foreach (var tool in new[] { "Combo Coach", "Rival Tally", "Set Planner" }) await Expect(Row(tool)).ToContainTextAsync("Blocked by you just now");
        Assert.Equal((3, 0), await InTheDatabase());

        await Message.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Undo" }).ClickAsync();

        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("5 tools can read your scores");
        await Expect(_page.Locator(".piu-lineend input:checked")).ToHaveCountAsync(5);
        Assert.Equal((0, 0), await InTheDatabase());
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

    [Fact]
    [Trait("Verifies", "PGSESS-004")]
    public async Task TheSessionWarningStaysAfterAPressBesideItAndConnectsOnlyWithTheTick()
    {
        await OpenAsync(1280, 820);
        var warning = _page.Locator("dialog.piu-dialog:modal");

        await Row("Session Mirror").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Connect", Exact = true }).ClickAsync();
        await Expect(warning).ToBeVisibleAsync(Patiently);
        await _page.Mouse.ClickAsync(8, 400);
        await Expect(warning).ToBeVisibleAsync();
        var trust = warning.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "I trust ToolMaker" });
        await Expect(trust).ToBeDisabledAsync();
        await warning.GetByRole(AriaRole.Checkbox).CheckAsync();
        await trust.ClickAsync();

        await Expect(warning).ToHaveCountAsync(0);
        await Expect(Under("You connected").Locator(".piu-listrow")).ToContainTextAsync("PIUGame session");
        Assert.Equal((0, 1), await InTheDatabase());
    }
}
