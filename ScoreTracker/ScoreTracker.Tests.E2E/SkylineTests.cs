using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SkylineTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int Sessions = 5;
    private const string BlazorItself = "**/_framework/blazor.web*.js";
    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private string Address => $"/Player/{_player}/Sessions";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Skyline", "Live");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        for (var night = 0; night < Sessions; night++)
        {
            var began = FirstNight.AddDays(night * 2);
            var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, began.AddMinutes(30), night + 1);
            for (var play = 0; play <= night; play++)
                await fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix2, _player, await fixture.Seed.SeedPhoenix2ChartAsync($"Song {night} {play}", 15 + play, play % 2 == 0 ? "Single" : "Double"), session,
                    began.AddMinutes(play * 3), 960_000 + play, "SuperbGame", new JudgementCounts(900, 20, 5, 1, 2, 400));
            await fixture.Seed.SeedMilestoneAsync(_player, session, began.AddMinutes(31), "PumbilityGain", 15_000 + night * 10, 15_010 + night * 10, mix: MixEnum.Phoenix2);
        }

        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 15_000 + Sessions * 10, singlesLevel: 1);
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheLivePageTakesThePlaceOfTheFirstScreenWithoutMovingAnything(int wide, int high)
    {
        var mayComeUp = await OpenWithoutTheLivePageAsync(wide, high);
        var before = await PlacesAsync();

        mayComeUp.SetResult();
        await LiveAsync();

        await Expect(_page.Locator("[data-sn-first]")).ToHaveCountAsync(0);
        Assert.Equal(0, await _page.EvaluateAsync<int>("() => document.querySelector('.piu-skyline').getAnimations({ subtree: true }).length"));
        PagePlaces.NothingMoved(before, await PlacesAsync());
    }

    private async Task<TaskCompletionSource> OpenWithoutTheLivePageAsync(int wide, int high)
    {
        var mayComeUp = new TaskCompletionSource();
        await _page.RouteAsync(BlazorItself, async route =>
        {
            await mayComeUp.Task;
            await route.ContinueAsync();
        });
        await _page.RouteAsync(new Regex(@"googleapis\.com|gstatic\.com", RegexOptions.None, AMoment), route => route.AbortAsync());
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync(Address, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Expect(_page.Locator("[data-sn-first] .piu-skyline .now").First).ToHaveAttributeAsync("data-more", "+1");
        await PagePlaces.StandsStillAsync(_page, "[data-sn-first] .sn-every > :last-child");
        return mayComeUp;
    }

    private Task LiveAsync() => Expect(_page.Locator("[data-sn-live] .piu-skyline .now").First).ToHaveAttributeAsync("data-more", new Regex(@"^\+\d+$", RegexOptions.None, AMoment), new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });

    private Task<PagePlaces.Place[]> PlacesAsync() => PagePlaces.OfEverythingInAsync(_page, ".sn-all", ".plot, img, svg, .piu-jacket, .peers > button");
}
