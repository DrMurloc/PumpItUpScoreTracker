using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CommunityToolsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int TooSoonToAnswer = 400;
    private const string Menu = "document.querySelector('.sh-slots').getBoundingClientRect()";

    private static readonly string[] WhatAPressSaves = ["ToolShare", "ToolBlock"];
    private static readonly string[] OnlyThePageReads = ["Tool"];

    private static readonly TimeSpan UntilTheSiteKnowsThatThePageIsGone = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ALookLater = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan LongEnoughToSave = TimeSpan.FromSeconds(20);

    private static readonly LocatorAssertionsToBeVisibleOptions Patiently = new() { Timeout = 60_000 };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Message => _page.Locator(".piu-toast:not([data-gone])");

    private ILocator Undo => Message.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Undo" });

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

    private async Task OpenAsync(int width, int height, int? reading = 5)
    {
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
        await _page.GotoAsync("/CommunityTools");
        await Expect(Row("Set Planner")).ToBeVisibleAsync(Patiently);
        if (reading != null) await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync($"{reading} tools can read your scores");
    }

    private ILocator Row(string tool) => _page.Locator($".piu-listrow:has(.title:has-text('{tool}'))");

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

    private async Task PullAsync(string first, string last)
    {
        var (from, to) = (await SwitchOf(first), await SwitchOf(last));
        await _page.Mouse.MoveAsync(from.X, from.Y);
        await _page.Mouse.DownAsync();
        await _page.Mouse.MoveAsync(to.X, to.Y, new MouseMoveOptions { Steps = 8 });
        await _page.Mouse.UpAsync();
    }

    private async Task LeaveWhileTheSiteWaitsForAsync(string[] tables, Func<Task> press, Func<Task>? next = null)
    {
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var holds = connection.BeginTransaction();
        await using (var hold = new SqlCommand(string.Concat(tables.Select(table => $"SELECT TOP 1 1 FROM [scores].[{table}] WITH (TABLOCKX, HOLDLOCK);")), connection, holds))
            await hold.ExecuteNonQueryAsync();

        await press();
        await using (var waiting = new SqlCommand("SELECT COUNT(*) FROM sys.dm_exec_requests WHERE [blocking_session_id] = @@SPID", connection, holds))
            await UntilAsync(async () => (int)(await waiting.ExecuteScalarAsync())! > 0);
        if (next != null) await next();
        await _page.GotoAsync("about:blank");
        await Task.Delay(UntilTheSiteKnowsThatThePageIsGone);
        await holds.RollbackAsync();
    }

    private static async Task UntilAsync(Func<Task<bool>> isSo)
    {
        for (var waited = TimeSpan.Zero; waited < LongEnoughToSave && !await isSo(); waited += ALookLater) await Task.Delay(ALookLater);
    }

    private async Task ExpectInTheDatabaseAsync(int blocked, int connected)
    {
        await UntilAsync(async () => await InTheDatabase() == (blocked, connected));
        Assert.Equal((blocked, connected), await InTheDatabase());
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task APullOverFiveSwitchesOffAllOfThemThoughThePageIsLeftAtOnce()
    {
        await OpenAsync(1280, 820);

        await LeaveWhileTheSiteWaitsForAsync(WhatAPressSaves, () => PullAsync("Arrow Count", "Step Stats"));

        await ExpectInTheDatabaseAsync(5, 0);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task UndoOfFivePutsAllOfThemBackAsTheyWereThoughThePageIsLeftAtOnce()
    {
        await OpenAsync(1280, 820);
        await PullAsync("Arrow Count", "Step Stats");
        await Expect(Message).ToContainTextAsync("5 tools can no longer read your scores");
        await Undo.FocusAsync();
        await ExpectInTheDatabaseAsync(5, 0);

        await LeaveWhileTheSiteWaitsForAsync(WhatAPressSaves, () => Undo.ClickAsync());

        await ExpectInTheDatabaseAsync(0, 0);
    }

    [Theory]
    [Trait("Verifies", "TOOLDIR-011")]
    [Trait("Verifies", "TOOLDIR-018")]
    [InlineData(".piu-listrow:has(.title:has-text('Set Planner')) .piu-lineend input", 2, true)]
    [InlineData("[data-start=all] input[role=switch]", 1, false)]
    public async Task ASecondPressIsSavedWhileThePageIsStillReadAgainAfterTheFirst(string second, int blocked, bool shares)
    {
        await OpenAsync(1280, 820);

        await LeaveWhileTheSiteWaitsForAsync(OnlyThePageReads, () => _page.PressAsync(Row("Combo Coach").Locator(".piu-lineend input")), async () =>
        {
            await _page.PressAsync(_page.Locator(second));
            await UntilAsync(async () => await WhatIsStoredAsync() == (blocked, shares));
        });

        Assert.Equal((blocked, shares), await WhatIsStoredAsync());
    }

    private async Task<(int Blocked, bool Shares)> WhatIsStoredAsync()
    {
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        return ((await InTheDatabase()).Blocked, await context.Database.SqlQuery<bool>($"SELECT [ShareWithAllTools] AS [Value] FROM [scores].[ToolSharePreference] WHERE [UserId] = {_player}").SingleAsync());
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    public async Task AToolThatWasSwitchedOffStaysOutWhenItsMakerTakesEverybodyLater()
    {
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"INSERT INTO [scores].[ToolShare] ([Id], [ToolId], [UserId], [Source], [GrantedAt]) SELECT NEWID(), [Id], {_player}, 'Direct', SYSDATETIMEOFFSET() FROM [scores].[Tool] WHERE [Name] = 'Stream Overlay'");
        await OpenAsync(1280, 820, reading: 6);
        await _page.PressAsync(Row("Stream Overlay").Locator(".piu-lineend input"));
        await Expect(Message).ToContainTextAsync("Stream Overlay can no longer read your scores");
        await Undo.FocusAsync();
        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("5 tools can read your scores");
        await Undo.ClickAsync();
        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("6 tools can read your scores");
        Assert.Equal((0, 1), await InTheDatabase());
        await _page.PressAsync(Row("Stream Overlay").Locator(".piu-lineend input"));
        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("5 tools can read your scores");

        await context.Database.ExecuteSqlAsync($"UPDATE [scores].[Tool] SET [AcceptsAllToolsShare] = 1 WHERE [Name] = 'Stream Overlay'");
        await _page.ReloadAsync();

        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("5 tools can read your scores");
        await Expect(Under("More tools")).ToContainTextAsync("Stream Overlay");
    }

    [Theory]
    [Trait("Verifies", "TOOLDIR-011")]
    [Trait("Verifies", "TOOLDIR-018")]
    [InlineData(".piu-listrow:has(.title:has-text('Set Planner')) .piu-lineend input")]
    [InlineData("[data-start=all] input[role=switch]")]
    public async Task ASwitchPressedWhileTheConnectionIsLostStaysAsItIs(string which)
    {
        await using var line = new Relay(new Uri(fixture.BaseUrl));
        await _browser.DisposeAsync();
        _browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = line.Address.ToString() });
        _page = await _browser.NewPageAsync();
        await OpenAsync(390, 844);
        var pressed = _page.Locator(which);

        await _page.EvaluateAsync("() => addEventListener('click', e => { window.wasASwitch = e.target.closest('label.piu-check') !== null; }, true)");

        await _page.LoseTheLineAsync(line);
        await _page.PressAsync(pressed);
        Assert.True(await _page.EvaluateAsync<bool>("() => window.wasASwitch"));
        await Expect(pressed).ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(pressed).ToBeCheckedAsync();
        await Row("Rival Tally").ScrollIntoViewIfNeededAsync();
        await PullAsync("Set Planner", "Rival Tally");
        await Expect(_page.Locator(".piu-lineend input:checked")).ToHaveCountAsync(5);

        await _page.GetTheLineBackAsync();
        await Expect(pressed).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(pressed).ToBeCheckedAsync();
        await _page.PressAsync(pressed);
        await Expect(_page.Locator(".piu-lineboard .hub")).Not.ToContainTextAsync("5 tools can read your scores");
        await Expect(pressed).Not.ToBeCheckedAsync();
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(750, 740)]
    public async Task AMessageStandsOnTheMenuOfThePhoneAndGoesDownWithIt(int width, int height)
    {
        await OpenAsync(width, height);
        await _page.PressAsync(Row("Set Planner").Locator(".piu-lineend input"));
        await Undo.FocusAsync();

        await _page.EvaluateAsync("() => document.documentElement.classList.remove('nav-away')");
        await FootOfTheMessageAsync($"foot <= {Menu}.top && foot > {Menu}.top - 24");
        await _page.EvaluateAsync("() => document.documentElement.classList.add('nav-away')");
        await FootOfTheMessageAsync("foot <= innerHeight && foot > innerHeight - 24");
    }

    private Task FootOfTheMessageAsync(string isRight) => _page.WaitForFunctionAsync(
        $"() => {{ const foot = document.querySelector('.piu-toast:not([data-gone])').getBoundingClientRect().bottom; return document.querySelector('.sh-slots').getAnimations().length === 0 && {isRight}; }}");

    [Theory]
    [InlineData("ko-KR", "keep-all")]
    [InlineData("ja-JP", "auto-phrase")]
    public async Task AMessageBreaksItsLinesBetweenWordsAsThePageDoes(string language, string breaks)
    {
        await fixture.Seed.SeedCultureAsync(_player, language);
        await OpenAsync(390, 844, reading: null);

        await _page.PressAsync(Row("Set Planner").Locator(".piu-lineend input"));

        await Expect(Message).ToHaveCSSAsync("word-break", breaks);
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-011")]
    [Trait("Verifies", "WIRE-003")]
    public async Task ThreeSwitchedOffInOnePullAreOneMessageAndUndoLeavesThemAsTheyWere()
    {
        await OpenAsync(1280, 820);

        await PullAsync("Combo Coach", "Set Planner");

        await Expect(Message).ToContainTextAsync("3 tools can no longer read your scores");
        await Expect(Message).ToHaveCountAsync(1);
        await Undo.FocusAsync();
        await Expect(_page.Locator(".piu-lineboard .hub")).ToContainTextAsync("2 tools can read your scores");
        foreach (var tool in new[] { "Combo Coach", "Rival Tally", "Set Planner" }) await Expect(Row(tool)).ToContainTextAsync("Blocked by you just now");
        Assert.Equal((3, 0), await InTheDatabase());

        await Undo.ClickAsync();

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
