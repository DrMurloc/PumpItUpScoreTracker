using System.Text.RegularExpressions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SkylineBoardsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string BlazorItself = "**/_framework/blazor.web*.js";

    private static readonly DateTimeOffset Night = new(2026, 9, 8, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset WeekEnds = new(2026, 9, 14, 5, 0, 7, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private readonly List<IBrowserContext> _browsers = [];
    private Guid _player;

    private string Address => $"/Player/{_player}/Sessions";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Skyline", "Live");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        var before = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, Night.AddDays(-7), 1);
        await PlayAsync(await fixture.Seed.SeedPhoenix2ChartAsync("Before", 15, "Single"), before, Night.AddDays(-7));

        var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, Night.AddMinutes(30), 4);
        for (var at = 0; at < 4; at++)
        {
            var chart = await fixture.Seed.SeedPhoenix2ChartAsync($"Weekly {at}", 20 - at, "Double");
            await PlayAsync(chart, session, Night.AddMinutes(at * 3));
            await fixture.Seed.SeedFinishedWeeklyEntryAsync(_player, chart, WeekEnds, 960_000, MixEnum.Phoenix2);
            await fixture.Seed.SeedMilestoneAsync(_player, null, Night.AddMinutes(30), "WeeklyPlacement", newValue: at + 1, title: $"Weekly {at}", detail: $"D{20 - at}", mix: MixEnum.Phoenix2);
            if (at == 0) await fixture.Seed.SeedFinishedDailyStepAsync(_player, chart, new DateTimeOffset(2026, 9, 8, 5, 0, 9, TimeSpan.Zero), 1, 960_000, MixEnum.Phoenix2);
        }
    }

    public async Task DisposeAsync()
    {
        foreach (var browser in _browsers) await browser.DisposeAsync();
    }

    [Theory]
    [Trait("Verifies", "SESSION-026")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task AFactUnderTheHeadlineLeadsToItsCard(int wide, int high)
    {
        var page = await ThePlayersOwnAsync(wide, high);
        await page.GotoAsync(Address);
        await Expect(page.Locator("[data-sn-first]")).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });

        foreach (var (fact, card) in new[] { ("4 Weekly Charts, 1st on 1", "1st on 1 of 4 Weekly Charts"), ("Daily Step, 1st of 1", "Daily Step") })
        {
            await page.Locator(".sn-facts > button").Filter(new LocatorFilterOptions { HasText = fact }).ClickAsync();

            var it = page.Locator(".sn-built > .piu-built").Filter(new LocatorFilterOptions { HasText = card });
            await Expect(it).ToBeFocusedAsync();
            await Expect(it).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
            await page.EvaluateAsync("() => scrollTo(0, 0)");
        }
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    public async Task PutAwayOnOneDeviceTheOfferIsGoneOnAnotherToo()
    {
        var page = await ThePlayersOwnAsync(1280, 820);
        await page.GotoAsync(Address);
        var offer = page.Locator("[data-sn-live] [data-sn-offer]");
        await Expect(offer).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        await offer.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Hide this" }).ClickAsync();
        await Expect(offer).ToBeHiddenAsync();
        await SavedAsync("Sessions__HardmodeBannerDismissed");

        var phone = await ThePlayersOwnAsync(390, 844);
        await phone.GotoAsync(Address);
        await Expect(phone.Locator("[data-sn-live] .sn-built")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(phone.Locator("[data-sn-offer]")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    public async Task PutAwayBeforeTheLivePageIsUpTheOfferIsGoneForGoodAllTheSame()
    {
        var page = await ThePlayersOwnAsync(1280, 820);
        var mayComeUp = new TaskCompletionSource();
        await page.RouteAsync(BlazorItself, async route =>
        {
            await mayComeUp.Task;
            await route.ContinueAsync();
        });
        await page.GotoAsync(Address, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        var offer = page.Locator("[data-sn-first] [data-sn-offer]");
        await Expect(offer).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        await offer.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Hide this" }).ClickAsync();
        await Expect(offer).ToBeHiddenAsync();
        mayComeUp.SetResult();

        await SavedAsync("Sessions__HardmodeBannerDismissed");
        await Expect(page.Locator("[data-sn-first]")).ToHaveCountAsync(0);
        await Expect(page.Locator("[data-sn-offer]")).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheLivePageTakesTheBoardsAndTheOfferOverWithoutMovingThem(int wide, int high)
    {
        var page = await ThePlayersOwnAsync(wide, high);
        var mayComeUp = new TaskCompletionSource();
        await page.RouteAsync(BlazorItself, async route =>
        {
            await mayComeUp.Task;
            await route.ContinueAsync();
        });
        await page.RouteAsync(new Regex(@"googleapis\.com|gstatic\.com", RegexOptions.None, AMoment), route => route.AbortAsync());
        await page.GotoAsync(Address, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Expect(page.Locator("[data-sn-first] [data-sn-offer]")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await PagePlaces.StandsStillAsync(page, "[data-sn-first] .sn-every > :last-child");
        var before = await PlacesAsync(page);

        mayComeUp.SetResult();
        await Expect(page.Locator("[data-sn-live] [data-sn-offer]")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        await Expect(page.Locator("[data-sn-first]")).ToHaveCountAsync(0);
        PagePlaces.NothingMoved(before, await PlacesAsync(page));
    }

    private async Task SavedAsync(string setting)
    {
        using var enough = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var visit = fixture.Site.CreateScope();
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        while (!(await mediator.Send(new GetUserUiSettingsQuery(_player), enough.Token)).ContainsKey(setting)) await Task.Delay(TimeSpan.FromMilliseconds(50), enough.Token);
    }

    private async Task<IPage> ThePlayersOwnAsync(int wide, int high)
    {
        var browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _browsers.Add(browser);
        var page = await browser.NewPageAsync();
        await page.SetViewportSizeAsync(wide, high);
        var signedIn = await browser.APIRequest.PostAsync("/Login/Dev", new APIRequestContextOptions { Form = browser.APIRequest.CreateFormData().Set("userId", _player.ToString()) });
        Assert.True(signedIn.Ok);
        return page;
    }

    private Task PlayAsync(Guid chart, Guid session, DateTimeOffset at) => fixture.Seed.SeedJournalRowAsync(_player, chart, at, 960_000, "SuperbGame", false, sessionId: session, mix: MixEnum.Phoenix2);

    private static Task<PagePlaces.Place[]> PlacesAsync(IPage page) => PagePlaces.OfEverythingInAsync(page, ".sn-all", ".plot, img, svg, .piu-jacket, .peers > button");
}
