using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
public sealed class AllMixesOnTheSiteTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;
    private Guid _pickMe;

    private ILocator Live => _page.Locator("[data-cl-live]");

    private ILocator Which => Live.Locator(".mx-which button:visible");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.EveryMix), nameof(FeatureState.Live));
        _pickMe = await fixture.Seed.SeedXXChartAsync("PICK ME", 17, "Single");
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 22, "Double");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, _player);
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Fact]
    [Trait("Verifies", "CHLIST-020")]
    [Trait("Verifies", "RECORD-001")]
    public async Task ALetterOnAnOldMixIsSavedThereAndStandsOnItsCard()
    {
        await _page.GotoAsync("/Charts?Mixes=All");
        var card = Live.Locator(".piu-chart").Filter(new LocatorFilterOptions { HasText = "PICK ME" });
        await Expect(card.Locator(".of")).ToHaveTextAsync("XX");

        await card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Record a score on XX" }).ClickAsync();
        var form = _page.Locator("dialog:modal");
        await Expect(form).ToContainTextAsync("XX");
        await form.Locator(".pick > [value='SS']").ClickAsync();
        await form.Locator("[data-saves]").ClickAsync();

        await Expect(card).ToHaveAttributeAsync("data-state", "passed");
        await Expect(_page.Locator(".piu-toast")).ToHaveTextAsync("Recorded PICK ME S17");
        await Expect(Live.Locator(".piu-chart")).ToHaveCountAsync(3);
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(["SS"], await database.Database.SqlQuery<string>($"SELECT [LetterGrade] AS [Value] FROM [scores].[BestAttempt] WHERE [UserId] = {_player} AND [ChartId] = {_pickMe} AND [MixId] = {MixIds.XX} AND [IsBroken] = 0").ToArrayAsync());
    }

    [Fact]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CURMIX-003")]
    public async Task ThePillShowsTheMixItNamesAndLeavesTheFilterAsItIs()
    {
        await _page.GotoAsync("/Charts?Mixes=xx..phoenix&Filter=level < S22");
        await Expect(Live.Locator(".piu-chart .name")).ToContainTextAsync(["Conflict", "PICK ME"]);
        await Expect(Which).ToContainTextAsync(["Phoenix 2", "All Mixes"]);

        await _page.Locator("[data-panel=bar] [data-panel=mix]").ClickAsync();
        await _page.Locator("[data-panel=bar] [data-panel=mixes]").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Phoenix", Exact = true }).ClickAsync();

        await Expect(Which).ToContainTextAsync(["Phoenix", "All Mixes"]);
        await Expect(Live.Locator(".piu-chart .name")).ToContainTextAsync(["Conflict"]);
        await Expect(Live.Locator(".piu-mixbar")).ToHaveCountAsync(0);
        Assert.Equal("?Filter=level < S22", Uri.UnescapeDataString(new Uri(_page.Url).Query).Replace('+', ' '));
    }
}
