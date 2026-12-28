using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SkylineBuiltOnTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int CardsOfTheNight = 9;
    private const string BlazorItself = "**/_framework/blazor.web*.js";

    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Cards => _page.Locator("[data-sn-live] .sn-built > .piu-built");

    private ILocator CardsInSight => _page.Locator("[data-sn-live] .sn-built > .piu-built:visible");

    private ILocator Rest => _page.Locator("[data-sn-live] .sn-built + .sn-after [data-sn-more]");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Skyline", "Live");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        var tried = new List<Guid>();
        for (var at = 0; at < 3; at++) tried.Add(await fixture.Seed.SeedPhoenix2ChartAsync($"Tried {at}", 15, "Single"));
        var known = await fixture.Seed.SeedPhoenix2ChartAsync("Known", 15, "Single");

        var first = await ASessionAsync(FirstNight);
        foreach (var chart in tried) await PlayAsync(chart, first, FirstNight, 700_000, isBroken: true);
        await PlayAsync(known, first, FirstNight.AddMinutes(3), 950_000);

        var night = FirstNight.AddDays(9);
        var second = await ASessionAsync(night);
        foreach (var chart in tried) await PlayAsync(chart, second, night, 960_000);
        await PlayAsync(known, second, night.AddMinutes(3), 955_000);
        await MovedAsync(second, night, "TitleCompleted", title: "SCROOGE");
        await MovedAsync(second, night, "FolderProgress", detail: "S15|80|AA|60|");
        await MovedAsync(second, night, "SinglesPumbilityGain", 5_000, 5_700);
        await MovedAsync(second, night, "SinglesCompetitiveGain", 14.8, 15.1);
        await MovedAsync(second, night, "PumbilityGain", 17_190, 17_210);
        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_210, singlesLevel: 15.1);

        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Theory]
    [Trait("Verifies", "BUILTON-010")]
    [InlineData(1280, 820, 6, "Show 3 more")]
    [InlineData(750, 740, 6, "Show 3 more")]
    [InlineData(390, 844, 4, "Show 5 more")]
    public async Task ThereAreSixCardsAtFirstOrFourOnAPhoneAndAPressGoesOnAtTheNextOne(int wide, int high, int atFirst, string button)
    {
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync($"/Player/{_player}/Sessions");
        await Expect(CardsInSight).ToHaveCountAsync(atFirst);

        await Rest.GetByText(button).ClickAsync();

        await Expect(CardsInSight).ToHaveCountAsync(CardsOfTheNight);
        await Expect(Cards.Nth(atFirst)).ToBeFocusedAsync();
        await Expect(Rest).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheLivePageTakesTheCardsOverWithoutMovingThem(int wide, int high)
    {
        var mayComeUp = new TaskCompletionSource();
        await _page.RouteAsync(BlazorItself, async route =>
        {
            await mayComeUp.Task;
            await route.ContinueAsync();
        });
        await _page.RouteAsync(new Regex(@"googleapis\.com|gstatic\.com", RegexOptions.None, AMoment), route => route.AbortAsync());
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync($"/Player/{_player}/Sessions", new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await TowersOfAsync("[data-sn-first]");
        await PagePlaces.StandsStillAsync(_page, "[data-sn-first] .sn-every > :last-child");
        var before = await PlacesAsync();

        mayComeUp.SetResult();
        await TowersOfAsync("[data-sn-live]");

        await Expect(_page.Locator("[data-sn-first]")).ToHaveCountAsync(0);
        PagePlaces.NothingMoved(before, await PlacesAsync());
    }

    private Task TowersOfAsync(string page) => Expect(_page.Locator($"{page} .piu-skyline .now").First).ToHaveAttributeAsync("data-more", "+3", new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });

    private Task<Guid> ASessionAsync(DateTimeOffset night) => fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, night.AddMinutes(30), 4);

    private Task PlayAsync(Guid chart, Guid session, DateTimeOffset at, int score, bool isBroken = false) => fixture.Seed.SeedJournalRowAsync(_player, chart, at, score, "SuperbGame", isBroken, sessionId: session, mix: MixEnum.Phoenix2);

    private Task MovedAsync(Guid session, DateTimeOffset night, string kind, double? from = null, double? to = null, string? title = null, string? detail = null) =>
        fixture.Seed.SeedMilestoneAsync(_player, session, night.AddMinutes(31), kind, from, to, title, detail, mix: MixEnum.Phoenix2);

    private Task<PagePlaces.Place[]> PlacesAsync() => PagePlaces.OfEverythingInAsync(_page, ".sn-all", ".plot, img, svg, .piu-jacket, .peers > button");
}
