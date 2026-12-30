using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
public sealed class RecordedScoreTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    private ILocator Form => _page.Locator("#wk-record:modal");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        _player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        var rival = await fixture.Seed.SeedUserAsync("PLAYER1");
        await fixture.Seed.SeedRivalAsync(_player, rival);
        foreach (var (song, level, type) in new[] { ("Napalm", 22, "Single"), ("Conflict", 20, "Double") })
        {
            var chart = await fixture.Seed.SeedPhoenixChartAsync(song, level, type);
            await fixture.Seed.SeedWeeklyChartAsync(chart, DateTimeOffset.UtcNow.AddDays(3));
            await fixture.Seed.SeedWeeklyEntryAsync(await fixture.Seed.SeedUserAsync($"Leader of {song}"), chart, 990_000);
            await fixture.Seed.SeedWeeklyEntryAsync(rival, chart, 970_000);
        }

        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, _player);
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-022")]
    public async Task ARecordedScoreComesBackToTheSameBoardInTheSameGroupAndIsThePlayersScoreNowhereElse()
    {
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.OpenBoard), nameof(FeatureState.Live));
        await _page.GotoAsync("/WeeklyCharts?who=rivals");
        await _page.WaitForFunctionAsync("() => ['data-week-ready', 'data-record-ready'].every(name => document.documentElement.hasAttribute(name))");
        await _page.Locator(".wk-side [data-key=d20]").ClickAsync();
        await Expect(Now).ToHaveAttributeAsync("data-key", "d20");
        await Now.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Record" }).ClickAsync();
        await Expect(Form.Locator("h2")).ToHaveTextAsync("Conflict");
        await Form.Locator("select").SelectOptionAsync("Broken");
        await Form.Locator(".digits > input").FillAsync("980500");
        await Form.Locator("[type=submit]").ClickAsync();

        await Expect(_page.Locator(".piu-toast")).ToHaveTextAsync("980,500 is on the board, #1");
        await Expect(Now).ToHaveAttributeAsync("data-key", "d20");
        await Expect(Now.Locator("[data-mark=you]")).ToContainTextAsync("Broken");
        await Expect(Now.Locator("[data-mark=you]")).ToContainTextAsync("2 overall");
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?who=rivals&chart=d20$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(["RoughGame"], await database.Database.SqlQuery<string>($"SELECT [Plate] AS [Value] FROM [scores].[WeeklyUserEntry] WHERE [UserId] = {_player} AND [IsBroken] = 1 AND [Score] = 980500").ToArrayAsync());
        Assert.Equal(0, await database.Database.SqlQuery<int>($"SELECT (SELECT COUNT(*) FROM [scores].[PhoenixRecord] WHERE [UserId] = {_player}) + (SELECT COUNT(*) FROM [scores].[ScoreEventJournal] WHERE [UserId] = {_player}) AS [Value]").SingleAsync());
    }

    [Fact]
    public async Task SoItDoesOnTodaysPageForAsLongAsThatIsWherePlayersRecord()
    {
        await _page.GotoAsync("/WeeklyCharts");
        await _page.WaitForFunctionAsync("() => document.documentElement.hasAttribute('data-challenge-ready')");
        await _page.Locator("[data-challenge-record]").First.ClickAsync();
        var form = _page.Locator(".mud-dialog");
        await form.Locator("input").First.FillAsync("987654");
        await form.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Submit" }).ClickAsync();

        await Expect(_page.Locator(".challenge-card-line.mine").First).ToContainTextAsync("987,654");
    }
}
