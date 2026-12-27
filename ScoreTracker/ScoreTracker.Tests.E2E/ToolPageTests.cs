using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolPageTests : IAsyncLifetime
{
    private static readonly Guid Tool = Guid.Parse("7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3");
    private static readonly string Address = $"/Developers/{Tool}";

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private Guid _maker;
    private IPage _page = null!;

    public ToolPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    private ILocator Picture => _page.Locator(".piu-linemap");

    private ILocator Open => Picture.Locator(".stop[aria-current] .words b");

    private ILocator Today => _page.Locator(".ct-console-head");

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        await _fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.CommunityToolsPages), nameof(FeatureState.Live));
        _maker = await _fixture.Seed.SeedUserAsync("NIGHTJAR");
        await SeedToolAsync(_maker);
        await SignInAsync(await _fixture.NewBrowserContextAsync());
    }

    private async Task SignInAsync(IBrowserContext browser)
    {
        if (_browser != null) await _browser.DisposeAsync();
        _browser = browser;
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _maker.ToString());
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SeedToolAsync(Guid maker)
    {
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO [scores].[ExternalLogin] ([LoginProvider], [ExternalId], [UserId]) VALUES ('Discord', 'made-up', {maker});
            INSERT INTO [scores].[Tool] ([Id], [OwnerUserId], [Name], [Description], [Visibility], [AcceptsAllToolsShare], [WebhookMode], [CreatedAt], [AgreedToRulesAt], [Kind])
            VALUES ({Tool}, {maker}, 'Arrow Almanac', 'What to play next', 'Private', 1, 'None', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 'Integrated');
            INSERT INTO [scores].[ToolApiKey] ([Id], [ToolId], [Name], [KeyHash], [Last4], [CreatedAt], [LastUsedAt]) VALUES (NEWID(), {Tool}, 'production', 'made-up', '9f3e', DATEADD(day, -3, SYSDATETIMEOFFSET()), SYSDATETIMEOFFSET());
            INSERT INTO [scores].[ToolActivity] ([Id], [ToolId], [EventType], [OccurredAt], [WindowStart], [Count], [Detail])
            SELECT NEWID(), {Tool}, 'KeyUsed', DATEADD(hour, -[value], SYSDATETIMEOFFSET()), DATEADD(hour, -[value], SYSDATETIMEOFFSET()), 40, 'production' FROM GENERATE_SERIES(0, 20);
            """);
    }

    private async Task OpenAsync(string address)
    {
        await _page.GotoAsync(address);
        await Expect(Picture).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Picture.EvaluateAsync("picture => { picture.isTheSameOne = true; }");
    }

    private Task IsTheSamePicture() => Expect(Picture).ToHaveJSPropertyAsync("isTheSameOne", true);

    private Task IsAt(string address) => Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + address);

    private Task PressAsync(string words) => Picture.Locator("a").Filter(new LocatorFilterOptions { HasText = words }).ClickAsync();

    [Theory]
    [Trait("Verifies", "CONSOLE-011")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task APressedStopChangesTheAddressAndKeepsThePictureAndBackAndForwardDoToo(int width, int height)
    {
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync("/About");
        await OpenAsync(Address);
        await Expect(Open).ToHaveCountAsync(0);

        await PressAsync("What ran");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await IsAt($"{Address}/insights");
        await IsTheSamePicture();
        await Expect(Picture.Locator(".shows h2")).ToBeFocusedAsync();
        await Expect(Picture.Locator(".shows h2")).ToBeInViewportAsync();

        await _page.GoBackAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await IsAt(Address);
        await IsTheSamePicture();

        await _page.GoForwardAsync();
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await IsTheSamePicture();

        await _page.ReloadAsync();
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await _page.GoBackAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await _page.GoBackAsync();
        await IsAt("/About");
    }

    private async Task LoseTheLineOnAsync(Relay line, string address)
    {
        await _page.RouteAsync("**/_blazor/negotiate**", route => new Uri(_page.Url).AbsolutePath == address ? route.AbortAsync() : route.ContinueAsync());
        line.Cut();
        line.Restore();
        await Expect(_page.Locator("#components-reconnect-modal:is(.components-reconnect-show, .components-reconnect-retrying)")).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public async Task APressOrAStepBackWhileTheConnectionIsLostStillShowsWhatTheAddressSays()
    {
        await using var line = new Relay(new Uri(_fixture.BaseUrl));
        await SignInAsync(await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = line.Address.ToString() }));
        await OpenAsync(Address);

        await LoseTheLineOnAsync(line, Address);
        await PressAsync("What ran");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await Expect(_page).ToHaveURLAsync($"{line.Address}{Address[1..]}/insights");

        await _page.UnrouteAllAsync();
        await OpenAsync(Address);
        await PressAsync("What ran");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await LoseTheLineOnAsync(line, $"{Address}/insights");
        await _page.GoBackAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await Expect(Picture).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    [Trait("Verifies", "INSIGHT-010")]
    public async Task ASentLinkAndAnOldAddressOpenTheSameLine()
    {
        await OpenAsync($"{Address}/insights");
        await Expect(Open).ToHaveTextAsync("PIU Scores");

        await OpenAsync($"{Address}/Console");
        await IsAt($"{Address}/insights");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
    }

    [Theory]
    [InlineData("Directory", "#directory")]
    [InlineData("Invite links", "/players")]
    public async Task ALineWithoutAnInsideYetOpensTheSectionOfTodayAndBackBringsThePicture(string line, string address)
    {
        await OpenAsync(Address);

        await PressAsync(line);
        await Expect(Today).ToBeVisibleAsync();
        await IsAt(Address + address);
        await Expect(Picture).ToHaveCountAsync(0);

        await _page.GoBackAsync();
        await Expect(Picture).ToBeVisibleAsync();
        await Expect(Today).ToHaveCountAsync(0);
        await IsAt(Address);

        await _page.GoForwardAsync();
        await Expect(Today).ToBeVisibleAsync();
        await _page.ReloadAsync();
        await Expect(Today).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-025")]
    [InlineData("Integrated")]
    [InlineData("ListingOnly")]
    public async Task AMakerWithoutDiscordHasTheWayToLinkItOnceAtEverySize(string kind)
    {
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"DELETE FROM [scores].[ExternalLogin]; UPDATE [scores].[Tool] SET [Kind] = {kind};");
        await OpenAsync(Address);
        await Expect(_page.GetByText("Only you can use this tool right now.")).ToBeVisibleAsync();

        foreach (var (width, height) in new[] { (1280, 820), (750, 740), (390, 844) })
        {
            await _page.SetViewportSizeAsync(width, height);
            await Expect(_page.Locator("a[data-discord]:visible")).ToHaveCountAsync(1);
        }
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-003")]
    public async Task AMakerWithOneToolLandsOnItsPageAndBackLeadsToWhereTheyCameFrom()
    {
        await _page.GotoAsync("/About");
        await _page.GotoAsync("/Developers");
        await Expect(Picture).ToBeVisibleAsync();
        await IsAt(Address);

        await _page.GoBackAsync();
        await IsAt("/About");

        await OpenAsync(Address);
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "More" }).ClickAsync();
        await _page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Make another tool" }).ClickAsync();
        await Expect(_page.GetByText("I have read these, and my tool follows them.")).ToBeVisibleAsync();
        await IsAt("/Developers?new");
    }

    [Theory]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheGreyPictureIsAsTallAsTheOneThatComes(int width, int height)
    {
        await _page.SetViewportSizeAsync(width, height);
        await _page.AddInitScriptAsync("""
            new MutationObserver(() => {
                const grey = document.querySelector('.tp-waits');
                if (grey) window.greyHeight = grey.getBoundingClientRect().height;
            }).observe(document, { subtree: true, childList: true });
            """);

        await OpenAsync(Address);

        var grey = await _page.EvaluateAsync<double>("() => window.greyHeight");
        var real = await _page.EvaluateAsync<double>("""
            () => {
                const parts = [...document.querySelectorAll('.piu-linemap :is(.stop, .strand)')].map(part => part.getBoundingClientRect());
                return Math.max(...parts.map(part => part.bottom)) - Math.min(...parts.map(part => part.top));
            }
            """);
        Assert.InRange(grey, real - 24, real + 24);
    }
}
