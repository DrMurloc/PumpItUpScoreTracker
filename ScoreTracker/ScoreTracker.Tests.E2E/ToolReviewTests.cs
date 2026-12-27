using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolReviewTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Address = "/Admin/CommunityTools";
    private const string LastInTheList = "Stamina Notes";

    private static readonly string[] Tools = ["Arrow Almanac", "Combo Coach", "Folder Counter", "My Tool", "Pad Log", "Rival Tally", "Score Bot", "Score Cards", "Set Planner", LastInTheList];

    private static readonly LocatorAssertionsToBeVisibleOptions Patiently = new() { Timeout = 60_000 };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _owner;
    private Guid _player;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.CommunityToolsPages), nameof(FeatureState.SemiDark));
        _owner = await fixture.Seed.SeedOwnerAsync();
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedToolsReadingEverybodyAsync(_player, Tools);
        _browser = await fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SignInAsync(Guid who)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            who.ToString());
    }

    private ILocator Row(string tool) => _page.Locator(".piu-lineboard .piu-listrow").Filter(new LocatorFilterOptions { HasText = $"{tool} by" });

    private async Task LeaveByAsync(string tool)
    {
        await Row(tool).GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Manage" }).ClickAsync();
        await Expect(_page.Locator("h1")).ToHaveTextAsync(tool, new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
    }

    private async Task StandsOpenInViewAsync(string tool)
    {
        await Expect(Row(tool).Locator(".title")).ToHaveAttributeAsync("aria-expanded", "true", new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".piu-lineboard .title[aria-expanded=true]")).ToHaveCountAsync(1);
        await Expect(Row(tool).Locator(".title")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        var isCovered = await Row(tool).Locator(".title").EvaluateAsync<bool>("title => { const { left, top } = title.getBoundingClientRect(); return !title.contains(document.elementFromPoint(left + 5, top + 5)); }");
        Assert.False(isCovered, $"something lies over {tool}");
    }

    [Theory]
    [Trait("Verifies", "REVIEW-009")]
    [Trait("Verifies", "REVIEW-010")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task BackFromAToolsPageTheRowItWasLeftFromIsOpen(int width, int height)
    {
        await _page.SetViewportSizeAsync(width, height);
        await SignInAsync(_owner);
        await _page.GotoAsync(Address);
        await Expect(Row(LastInTheList)).ToBeVisibleAsync(Patiently);

        await LeaveByAsync(LastInTheList);
        await _page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Tool Review" }).ClickAsync();
        await StandsOpenInViewAsync(LastInTheList);

        await LeaveByAsync("Rival Tally");
        await _page.GoBackAsync();
        await StandsOpenInViewAsync("Rival Tally");
    }

    [Theory]
    [Trait("Verifies", "REVIEW-001")]
    [Trait("Verifies", "NAV-017")]
    [InlineData(FeatureState.Live, false, 404)]
    [InlineData(FeatureState.Live, true, 404)]
    [InlineData(FeatureState.SemiDark, false, 302)]
    [InlineData(FeatureState.SemiDark, true, 302)]
    [InlineData(FeatureState.Dark, true, 302)]
    public async Task AnybodyButTheMaintainerGetsNothingOfThePage(FeatureState state, bool isSignedIn, int status)
    {
        await using (var context = await fixture.DbContextFactory.CreateDbContextAsync())
            await context.Database.ExecuteSqlAsync($"DELETE FROM [scores].[FeatureToggle]");
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.CommunityToolsPages), state.ToString());
        if (isSignedIn) await SignInAsync(_player);

        var answer = await _page.APIRequest.GetAsync(Address, new APIRequestContextOptions { MaxRedirects = 0 });

        Assert.Equal(status, answer.Status);
        Assert.Equal(status == 302 ? "/" : null, answer.Headers.TryGetValue("location", out var to) ? new Uri(new Uri(fixture.BaseUrl), to).AbsolutePath : null);
        await _page.GotoAsync(Address);
        await Expect(_page.Locator("body")).Not.ToContainTextAsync("Rival Tally");
        await Expect(_page.Locator("body")).Not.ToContainTextAsync("Tool Review");
    }

    [Fact]
    [Trait("Verifies", "REVIEW-009")]
    [Trait("Verifies", "REVIEW-011")]
    public async Task ABanIsAskedForInTheRowAndSaidOnceItsQuestionIsShut()
    {
        await SignInAsync(_owner);
        await _page.GotoAsync(Address);
        await Row("Set Planner").Locator(".title").ClickAsync(new LocatorClickOptions { Timeout = 60_000 });
        await Row("Set Planner").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Ban ToolMaker" }).ClickAsync();
        var question = _page.Locator("dialog.piu-dialog:modal");
        await Expect(question.Locator("h2")).ToHaveTextAsync("Ban ToolMaker from making tools?");

        await question.Locator("textarea").FillAsync("Ads on the site");
        await question.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Ban ToolMaker" }).ClickAsync();

        await Expect(_page.Locator("dialog.piu-dialog")).ToHaveCountAsync(0);
        await Expect(_page.Locator(".piu-toast:not([data-gone])")).ToContainTextAsync("ToolMaker can no longer make tools.");
        await Expect(_page.Locator(".piu-lineboard .piu-panel h3")).ToHaveTextAsync(["Tools that read nobody"]);
        await Expect(_page.Locator(".piu-lineboard .acts").Filter(new LocatorFilterOptions { HasText = "Lift ban" })).ToHaveCountAsync(Tools.Length);
        await Expect(_page.Locator(".piu-lines > [data-id]")).ToHaveCountAsync(0);
        await using (var after = await fixture.DbContextFactory.CreateDbContextAsync())
            Assert.Equal("Ads on the site", await after.Database.SqlQuery<string>($"SELECT [Notes] AS [Value] FROM [scores].[ToolMakerBan]").SingleAsync());

        await LeaveByAsync("Set Planner");
        await _page.GoBackAsync();
        await StandsOpenInViewAsync("Set Planner");
    }

    [Fact]
    [Trait("Verifies", "REVIEW-006")]
    public async Task AReasonIsTypedOnTheCardWithoutLeavingTheKeyboardAndReachesTheTool()
    {
        await using (var context = await fixture.DbContextFactory.CreateDbContextAsync())
            await context.Database.ExecuteSqlAsync($"UPDATE [scores].[Tool] SET [Visibility] = 'PendingApproval' WHERE [Name] = 'Set Planner'");
        await SignInAsync(_owner);
        await _page.GotoAsync(Address);
        var card = _page.Locator(".piu-grid > .piu-panel");
        var reject = card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Reject", Exact = true });
        await reject.FocusAsync(new LocatorFocusOptions { Timeout = 60_000 });

        await _page.Keyboard.PressAsync("Enter");
        await Expect(card.Locator("textarea")).ToBeFocusedAsync();
        await _page.Keyboard.PressAsync("Tab");
        await _page.Keyboard.PressAsync("Enter");
        await Expect(reject).ToBeFocusedAsync();
        await _page.Keyboard.PressAsync("Enter");
        await Expect(card.Locator("textarea")).ToBeFocusedAsync();
        await _page.Keyboard.TypeAsync("Say what it reads.");
        await card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Reject Set Planner" }).ClickAsync();

        await Expect(_page.Locator(".piu-toast:not([data-gone])")).ToContainTextAsync("Set Planner was turned down. Its maker reads why on their tool’s page.");
        await Expect(card).ToHaveCountAsync(0);
        await Expect(_page.Locator(".piu-empty")).ToContainTextAsync("Nothing waiting.");
        await using var after = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal("Rejected: Say what it reads.", await after.Database.SqlQuery<string>($"SELECT CONCAT([Visibility], ': ', [RejectionReason]) AS [Value] FROM [scores].[Tool] WHERE [Name] = 'Set Planner'").SingleAsync());
    }
}
