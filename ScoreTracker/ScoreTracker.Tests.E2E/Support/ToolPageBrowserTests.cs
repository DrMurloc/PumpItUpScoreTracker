using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Support;

[Collection("E2E")]
public abstract class ToolPageBrowserTests : IAsyncLifetime
{
    protected static readonly Guid Tool = Guid.Parse("7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3");
    protected static readonly string Address = $"/Developers/{Tool}";

    protected E2EAppFixture Fixture { get; }

    protected IBrowserContext Browser { get; private set; } = null!;

    protected Guid Maker { get; private set; }

    protected IPage Page { get; private set; } = null!;

    protected ToolPageBrowserTests(E2EAppFixture fixture)
    {
        Fixture = fixture;
    }

    protected ILocator Picture => Page.Locator(".piu-linemap");

    public async Task InitializeAsync()
    {
        await Fixture.ResetDatabaseAsync();
        await Fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await Fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.CommunityToolsPages), nameof(FeatureState.Live));
        Maker = await Fixture.Seed.SeedUserAsync("NIGHTJAR");
        await SeedToolAsync(Maker);
        await SignInAsync(await Fixture.NewBrowserContextAsync());
    }

    protected async Task SignInAsync(IBrowserContext browser)
    {
        if (Browser != null) await Browser.DisposeAsync();
        Browser = browser;
        Browser.SetDefaultTimeout(60_000);
        Page = await Browser.NewPageAsync();
        await Page.GotoAsync("/Login");
        await Page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            Maker.ToString());
    }

    public async Task DisposeAsync()
    {
        await Browser.DisposeAsync();
    }

    private async Task SeedToolAsync(Guid maker)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO [scores].[ExternalLogin] ([LoginProvider], [ExternalId], [UserId]) VALUES ('Discord', 'made-up', {maker});
            INSERT INTO [scores].[Tool] ([Id], [OwnerUserId], [Name], [Description], [Visibility], [AcceptsAllToolsShare], [WebhookMode], [CreatedAt], [AgreedToRulesAt], [Kind])
            VALUES ({Tool}, {maker}, 'Arrow Almanac', 'What to play next', 'Private', 1, 'None', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 'Integrated');
            INSERT INTO [scores].[ToolApiKey] ([Id], [ToolId], [Name], [KeyHash], [Last4], [CreatedAt], [LastUsedAt]) VALUES (NEWID(), {Tool}, 'production', 'made-up', '9f3e', DATEADD(day, -3, SYSDATETIMEOFFSET()), SYSDATETIMEOFFSET());
            INSERT INTO [scores].[ToolActivity] ([Id], [ToolId], [EventType], [OccurredAt], [WindowStart], [Count], [Detail])
            SELECT NEWID(), {Tool}, 'KeyUsed', DATEADD(hour, -[value], SYSDATETIMEOFFSET()), DATEADD(hour, -[value], SYSDATETIMEOFFSET()), 40, 'production' FROM GENERATE_SERIES(0, 20);
            """);
    }

    protected async Task OpenAsync(string address)
    {
        await Page.GotoAsync(address);
        await Expect(Picture).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Picture.EvaluateAsync("picture => { picture.isTheSameOne = true; }");
    }

    protected Task IsTheSamePicture() => Expect(Picture).ToHaveJSPropertyAsync("isTheSameOne", true);

    protected Task IsAt(string address) => Expect(Page).ToHaveURLAsync(Fixture.BaseUrl + address);

    protected Task PressAsync(string words) => Picture.Locator("a").Filter(new LocatorFilterOptions { HasText = words }).ClickAsync();
}
