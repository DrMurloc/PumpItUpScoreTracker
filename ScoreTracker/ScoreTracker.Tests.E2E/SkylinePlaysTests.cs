using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SkylinePlaysTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int Sessions = 10;
    private const int PlaysOfTheLast = 12;
    private const int LeastForAName = 85;
    private const string BlazorItself = "**/_framework/blazor.web*.js";

    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private readonly List<Guid> _sessions = [];
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private string Address => $"/Player/{_player}/Sessions";

    private ILocator Title => _page.Locator("h1");

    private ILocator Rows => _page.Locator("[data-sn-live] .sn-plays .piu-chartrow:visible");

    private ILocator Standings => _page.Locator("[data-sn-live] .sn-plays .peers > button");

    private ILocator March => _page.Locator("[data-sn-live] .sn-plays a[href*=MarchOfMurlocs]");

    private ILocator ChartDialog => _page.Locator(".mud-dialog.chart-details-dialog");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Skyline", "Live");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        var peers = await fixture.Seed.SeedUsersAsync(["PEER ONE", "PEER TWO", "PEER THREE"]);
        foreach (var player in peers.Append(_player)) await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, player, 15_000);
        for (var night = 0; night < Sessions; night++)
        {
            var began = FirstNight.AddDays(night * 2);
            var plays = night == Sessions - 1 ? PlaysOfTheLast : 1;
            var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, began.AddMinutes(60), plays);
            for (var play = 0; play < plays; play++)
            {
                var chart = await fixture.Seed.SeedPhoenix2ChartAsync($"Song {night} {play}", 20, "Single");
                await fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix2, _player, chart, session, began.AddMinutes(play * 3), 960_000 + play, "Superb Game", new JudgementCounts(900, 20, 5, 1, 2, 400));
                if (play % 3 != 2) await fixture.Seed.SeedPhoenix2ScoresAsync(peers.Select((peer, at) => (peer, chart, 950_000 + at * 7_000, false)));
            }

            await fixture.Seed.SeedMilestoneAsync(_player, session, began.AddMinutes(61), "PumbilityGain", 15_000 + night * 10, 15_010 + night * 10, mix: MixEnum.Phoenix2);
            _sessions.Add(session);
        }

        var (season, _) = await fixture.Seed.SeedMoMSeasonAsync("IX", DateTimeOffset.UtcNow.AddDays(-30), DateTimeOffset.UtcNow.AddDays(30));
        await fixture.Seed.SeedMoMBoardAsync(season, "IX", MixIds.For(MixEnum.Phoenix2));

        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Theory]
    [Trait("Verifies", "SESSION-016")]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(1280, 820, true)]
    [InlineData(1280, 820, false)]
    [InlineData(750, 740, true)]
    [InlineData(390, 844, true)]
    [InlineData(390, 844, false)]
    public async Task TheLivePageAndThenThePeersComeWithoutMovingAnything(int wide, int high, bool isYours)
    {
        if (isYours) await SignInAsync();

        await NothingMovesAsync(wide, high, "#2 of 4 peers", marches: isYours ? 1 : 0);
    }

    [Theory]
    [Trait("Verifies", "SESSION-016")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(412, 844)]
    [InlineData(390, 844)]
    [InlineData(360, 740)]
    public async Task APerfectGameAndAPlaceOfThreeDigitsHaveTheirRoomToo(int wide, int high)
    {
        var (perfect, far) = (await fixture.Seed.SeedPhoenix2ChartAsync("Perfect", 23, "Single"), await fixture.Seed.SeedPhoenix2ChartAsync("Far behind", 22, "Single"));
        var many = await fixture.Seed.SeedUsersAsync(Enumerable.Range(0, 120).Select(at => $"ONE OF MANY {at}"));
        foreach (var player in many) await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, player, 15_000);
        await fixture.Seed.SeedPhoenix2ScoresAsync(many.SelectMany((player, at) => new[] { (player, perfect, at < 12 ? 1_000_000 : 900_000, false), (player, far, at < 104 ? 990_000 : 900_000, false) }));
        foreach (var (chart, score, plate) in new[] { (perfect, 1_000_000, "Perfect Game"), (far, 960_000, "Superb Game") })
            await fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix2, _player, chart, _sessions[^1], FirstNight.AddDays((Sessions - 1) * 2).AddMinutes(45), score, plate, new JudgementCounts(900, 0, 0, 0, 0, 900));

        await NothingMovesAsync(wide, high, "PG · 12 of 120 peers have it");

        await Expect(Standings.Nth(1)).ToHaveTextAsync("#105 of 121 peers");
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [Trait("Verifies", "LANG-010")]
    [InlineData("ko-KR", 750, 740)]
    [InlineData("ja-JP", 750, 740)]
    [InlineData("en-ZW", 750, 740)]
    [InlineData("ko-KR", 390, 844)]
    public async Task AStageBreakLeavesTheSongNamesTheirRoom(string language, int wide, int high)
    {
        for (var at = 0; at < 3; at++)
            await fixture.Seed.SeedStageBreakAsync(MixEnum.Phoenix2, _player, await fixture.Seed.SeedPhoenix2ChartAsync($"Never finished {at}", 24, "Double"), _sessions[^1], FirstNight.AddDays((Sessions - 1) * 2).AddMinutes(45 + at * 3), judged: 750, noteCount: 1_000);
        await _browser.AddCookiesAsync([new Cookie { Name = ".AspNetCore.Culture", Value = $"c={language}|uic={language}", Url = fixture.BaseUrl }]);
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync(Address);
        await Expect(_page.Locator("[data-sn-first]")).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await Expect(Rows.Locator("[data-ended]")).ToHaveCountAsync(3);

        var names = await Rows.Locator(".name").EvaluateAllAsync<int[]>("names => names.map(name => name.parentElement.clientWidth)");

        Assert.All(names, room => Assert.InRange(room, LeastForAName, wide));
    }

    private async Task NothingMovesAsync(int wide, int high, string firstStanding, int marches = 0)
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
        await Expect(_page.Locator("[data-sn-first] .sn-every .piu-sessioncard").Nth(7)).ToBeAttachedAsync();
        await PagePlaces.StandsStillAsync(_page, "[data-sn-first] .sn-every > :last-child");
        await Expect(_page.Locator(".sn-plays .peers > button")).ToHaveCountAsync(0);
        var before = await PlacesAsync();

        mayComeUp.SetResult();
        await Expect(Standings.First).ToHaveTextAsync(firstStanding);

        await Expect(March).ToHaveCountAsync(marches);
        await Expect(_page.Locator("[data-sn-first]")).ToHaveCountAsync(0);
        PagePlaces.NothingMoved(before, await PlacesAsync());
    }

    [Fact]
    [Trait("Verifies", "SESSION-025")]
    [Trait("Verifies", "SESSION-026")]
    public async Task WithoutAConnectionTheFactsLeadToThePlaysAndACardOpensItsSession()
    {
        await _page.RouteAsync(BlazorItself, route => route.AbortAsync());
        await _page.SetViewportSizeAsync(1280, 500);
        await _page.GotoAsync(Address);

        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "12 plays" }).First.ClickAsync();
        await Expect(_page.Locator(".sn-plays")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = .5f });
        await Expect(_page.Locator(".sn-plays")).ToBeFocusedAsync();

        await _page.Locator(".piu-sessioncard").Nth(2).ClickAsync();

        await Expect(_page).ToHaveURLAsync(new Regex($"session={_sessions[^3]}$", RegexOptions.None, AMoment));
        await Expect(Title).ToContainTextAsync("Session 8, ");
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    [Trait("Verifies", "SESSION-022")]
    public async Task ACardShowsItsSessionInPlaceAndTheTopComesBackIntoView()
    {
        await _page.GotoAsync(Address);
        await Expect(Standings.First).ToBeVisibleAsync();
        await _page.EvaluateAsync("() => { window.isTheSamePage = true; }");
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Next page" }).ClickAsync();

        await _page.Locator(".piu-sessioncard").Nth(1).ClickAsync();

        await Expect(Title).ToContainTextAsync("Session 1, ");
        await Expect(Title).ToBeInViewportAsync();
        await Expect(_page).ToHaveURLAsync(new Regex($"session={_sessions[0]}$", RegexOptions.None, AMoment));
        await Expect(_page.Locator(".piu-sessioncard .when > b")).ToHaveTextAsync(["Session 2", "Session 1"]);
        await Expect(Rows).ToHaveCountAsync(1);
        Assert.True(await _page.EvaluateAsync<bool>("() => window.isTheSamePage"));
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData(1280, 820, 8)]
    [InlineData(390, 844, 5)]
    public async Task ShowingTheRestGoesOnAtTheNextPlay(int wide, int high, int atFirst)
    {
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync(Address);
        await Expect(Standings.First).ToBeVisibleAsync();
        await Expect(Rows).ToHaveCountAsync(atFirst);

        await _page.Locator("[data-sn-live] [data-sn-more]").ClickAsync();

        await Expect(Rows).ToHaveCountAsync(PlaysOfTheLast);
        await Expect(_page.Locator("[data-sn-more]")).ToHaveCountAsync(0);
        await Expect(Rows.Nth(atFirst).Locator(".name")).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "SESSION-018")]
    [Trait("Verifies", "SESSION-019")]
    public async Task WhatIsPressedOnAPlayOpensOverThePage()
    {
        await SignInAsync();
        await _page.GotoAsync(Address);
        await Expect(Standings.First).ToBeVisibleAsync();

        await Rows.First.Locator(".name").ClickAsync();
        await Expect(ChartDialog).ToBeVisibleAsync();
        await CloseAsync();

        await Rows.Filter(new LocatorFilterOptions { Has = _page.Locator(".peers > button") }).First.Locator(".piu-score").ClickAsync();
        await _page.Locator(".piu-standing .row").First.ClickAsync();
        await Expect(ChartDialog.Locator("[data-testid='cdt-tab-Leaderboard'][aria-selected=true]")).ToBeVisibleAsync();
        await Expect(_page.Locator(".piu-standing")).ToBeHiddenAsync();
        await CloseAsync();

        await Rows.First.Locator(".piu-judge").ClickAsync();
        await Expect(_page.GetByTestId("score-breakdown-dialog")).ToBeVisibleAsync();

        async Task CloseAsync()
        {
            await ChartDialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Close" }).ClickAsync();
            await Expect(ChartDialog).ToHaveCountAsync(0);
        }
    }

    private async Task SignInAsync()
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync("id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })", _player.ToString());
    }

    private Task<PagePlaces.Place[]> PlacesAsync() => PagePlaces.OfEverythingInAsync(_page, ".sn-all", ".plot, img, svg, .piu-jacket, .peers > button, .sn-march");
}
