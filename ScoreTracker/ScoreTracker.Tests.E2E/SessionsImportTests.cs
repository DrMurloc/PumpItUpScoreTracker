using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SessionsImportTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int Nights = 4;
    private const int AsManyAsTheMost = 768;
    private const float OnceImported = 120_000;
    private const string BlazorItself = "**/_framework/blazor.web*.js";
    private const string SavedLogin = "localStorage.getItem('piu.importCredential.v1')";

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
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        await _browser.RouteAsync(new Regex(@"googleapis\.com|gstatic\.com|e2e-files\.invalid", RegexOptions.None, AMoment), route => route.AbortAsync());
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, _player);
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    private static ILocator Bar(IPage page) => page.Locator("[data-sn-live] .piu-importbar");

    private static ILocator Says(IPage page) => Bar(page).Locator(".words > b");

    private static ILocator Button(IPage page) => Bar(page).GetByRole(AriaRole.Button);

    private static ILocator Headline(IPage page) => page.Locator("[data-sn-live] .sn-head > .piu-num");

    private static LocatorAssertionsToHaveTextOptions Within(float time) => new() { Timeout = time };

    private async Task<PretendBest[]> SeedNightsAsync()
    {
        var bests = new List<PretendBest>();
        for (var night = 0; night < Nights; night++)
        {
            var began = FirstNight.AddDays(night * 2);
            var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, began.AddMinutes(30), 3);
            for (var play = 0; play < 3; play++)
            {
                var (song, type, level) = ($"Song {night} {play}", play % 2 == 0 ? "Single" : "Double", 15 + play);
                await fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix2, _player, await fixture.Seed.SeedPhoenix2ChartAsync(song, level, type), session, began.AddMinutes(play * 3), 960_000, "SuperbGame", new JudgementCounts(900, 20, 5, 1, 2, 400));
                if (night == 0) bests.Add(new PretendBest(song, type, level, 970_000 + play, DateTimeOffset.UtcNow.AddMinutes(-play)));
            }

            await fixture.Seed.SeedMilestoneAsync(_player, session, began.AddMinutes(31), "PumbilityGain", 15_000 + night * 10, 15_010 + night * 10, mix: MixEnum.Phoenix2);
        }

        for (var fresh = 0; fresh < 40; fresh++)
        {
            var (song, type, level) = ($"Fresh {fresh}", fresh % 2 == 0 ? "Single" : "Double", 14 + fresh % 8);
            await fixture.Seed.SeedPhoenix2ChartAsync(song, level, type);
            bests.Add(new PretendBest(song, type, level, 950_000 + fresh, DateTimeOffset.UtcNow.AddMinutes(-10 - fresh)));
        }

        return bests.ToArray();
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-003")]
    [Trait("Verifies", "SESSIMP-004")]
    [Trait("Verifies", "SESSIMP-005")]
    [Trait("Verifies", "SESSIMP-006")]
    [Trait("Verifies", "SESSIMP-008")]
    [Trait("Verifies", "SESSIMP-009")]
    public async Task FromThePressOverTheLoginToTheSessionAndEveryPageShowsIt()
    {
        var site = PretendBestScores.On(fixture.PiuGame, await SeedNightsAsync()).WaitingAt(3);
        await _page.GotoAsync(Address);
        await Button(_page).ClickAsync(new LocatorClickOptions { Timeout = OnceImported });
        var login = _page.Locator("dialog:has(.sn-login)");
        var enter = login.Locator(".go .piu-btn");
        await Expect(login.Locator("[name=username]")).ToBeFocusedAsync();
        await Expect(enter).ToBeDisabledAsync();
        await login.Locator("[name=username]").FillAsync(PiuGameLoginFlow.Username);
        await login.Locator("[name=password]").FillAsync(PiuGameLoginFlow.Password);
        await login.GetByRole(AriaRole.Checkbox).ClickAsync();
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "I understand — remember it" }).ClickAsync();
        await Expect(login.GetByRole(AriaRole.Checkbox)).ToBeCheckedAsync();
        await login.Locator("[name=password]").PressAsync("Enter");

        await Expect(login.Locator(".ask")).ToHaveTextAsync("Choose a game card, then press Import again.");
        await Expect(login.GetByRole(AriaRole.Radio, new LocatorGetByRoleOptions { Name = PiuGameStubs.GameTag })).ToBeFocusedAsync();
        await _page.EvaluateAsync("() => scrollTo({ top: 400, behavior: 'instant' })");
        await enter.ClickAsync();

        await Expect(Says(_page)).ToHaveTextAsync("Reading page 2");
        await Expect(login).ToBeHiddenAsync();
        await Expect(Button(_page)).ToBeFocusedAsync();
        await _page.WaitForFunctionAsync("() => scrollY === 0");
        await Expect(_page.Locator("[data-sn-live] h1")).ToHaveTextAsync($"Import from the card {PiuGameStubs.GameTag}");
        Assert.Equal(0, await LitAsync(_page));
        Assert.DoesNotContain(PiuGameLoginFlow.Password, await _page.ContentAsync());

        var another = await _browser.NewPageAsync();
        await another.GotoAsync(Address);
        await Expect(Button(another)).ToHaveTextAsync("Importing", Within(OnceImported));
        site.GoOn();

        foreach (var page in new[] { _page, another })
        {
            await Expect(Says(page)).ToHaveTextAsync("Last import just now", Within(OnceImported));
            await Expect(Bar(page)).ToContainTextAsync($"43 scores from the card {PiuGameStubs.GameTag}.");
            await Expect(Headline(page)).ToHaveTextAsync("40 new passes");
            await Expect(page.Locator("[data-sn-live] [data-sn-total]")).ToHaveTextAsync("52");
            await page.WaitForFunctionAsync("() => document.querySelector('[data-sn-live] .piu-skyline').getAnimations({ subtree: true }).length === 0");
            Assert.Equal(40, await LitAsync(page));
        }

        Assert.DoesNotContain(PiuGameLoginFlow.Password, await _page.EvaluateAsync<string>(SavedLogin));
        await Button(_page).ClickAsync();
        await Expect(Says(_page)).ToHaveTextAsync(new Regex(@"You can import again in \d min\.$", RegexOptions.None, AMoment));
        await Expect(login).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-005")]
    [Trait("Verifies", "SESSIMP-009")]
    public async Task TheMostAFirstImportEverBroughtGrowsFromNothingOnAPhone()
    {
        await SeedChartsAsync(AsManyAsTheMost);
        PretendBestScores.On(fixture.PiuGame, Enumerable.Range(0, AsManyAsTheMost).Select(at => new PretendBest($"Song {at}", TypeOf(at), LevelOf(at), 900_000 + at, DateTimeOffset.UtcNow.AddMinutes(-at * 90))).ToArray());
        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync(Address);
        var login = _page.Locator("[data-sn-live] .sn-login");
        await Expect(login.Locator("[name=username]")).ToBeEditableAsync(new LocatorAssertionsToBeEditableOptions { Timeout = OnceImported });
        await login.Locator("[name=username]").FillAsync(PiuGameLoginFlow.Username);
        await login.Locator("[name=password]").FillAsync(PiuGameLoginFlow.Password);
        await login.Locator(".go .piu-btn").ClickAsync();
        await Expect(login.Locator(".ask")).ToBeVisibleAsync();
        await _page.EvaluateAsync("""
            () => {
              window.longest = 0;
              const look = () => { for (const one of document.querySelector('[data-sn-live] .piu-skyline').getAnimations({ subtree: true })) if (Number.isFinite(one.effect.getComputedTiming().endTime)) longest = Math.max(longest, one.effect.getComputedTiming().endTime); requestAnimationFrame(look); };
              look();
            }
            """);

        await login.Locator(".go .piu-btn").ClickAsync();

        await Expect(_page.Locator(".sn-just .sn-wall > span").First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = OnceImported });
        await Expect(Headline(_page)).ToHaveTextAsync($"The first {AsManyAsTheMost} passes", Within(OnceImported));
        await _page.WaitForFunctionAsync("() => document.querySelector('[data-sn-live] .piu-skyline').getAnimations({ subtree: true }).length === 0");
        Assert.Equal(AsManyAsTheMost, await LitAsync(_page));
        Assert.InRange(await _page.EvaluateAsync<double>("() => longest"), 1, 2_000);
        Assert.Equal(0, await _page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - innerWidth"));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-010")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    [InlineData(390, 500)]
    public async Task TheBarWaitsForTheConnectionAndNothingMovesWhenItIsUp(int wide, int high)
    {
        await SeedNightsAsync();
        await SeedLastImportAsync();
        var mayComeUp = new TaskCompletionSource();
        await _page.RouteAsync(BlazorItself, async route =>
        {
            await mayComeUp.Task;
            await route.ContinueAsync();
        });
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync(Address, new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        var first = _page.Locator("[data-sn-first]");
        await Expect(first.Locator(".piu-skyline .now").First).ToHaveAttributeAsync("data-more", new Regex(@"^\+\d", RegexOptions.None, AMoment));
        await PagePlaces.StandsStillAsync(_page, "[data-sn-first] .sn-every > :last-child");
        var before = await PlacesAsync();

        await Expect(first.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import", Exact = true })).ToBeDisabledAsync();
        await Expect(first.Locator(".piu-importbar .words > b")).ToHaveTextAsync("Last import Tue 1 Sep, 12:00 pm");
        await Expect(first.Locator("[data-sn-offline]")).ToHaveCSSAsync("visibility", "visible");
        PagePlaces.NothingMoved(before, await PlacesAsync());
        var down = await _page.EvaluateAsync<double>("high => { if (high < 600) scrollTo(0, document.documentElement.scrollHeight); return scrollY; }", high);
        before = await PlacesAsync();
        mayComeUp.SetResult();

        await Expect(Button(_page)).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = OnceImported });
        await Expect(first).ToHaveCountAsync(0);
        await Expect(_page.Locator("[data-sn-live] [data-sn-offline]")).ToBeHiddenAsync();
        Assert.Equal(down, await _page.EvaluateAsync<double>("() => scrollY"));
        PagePlaces.NothingMoved(before, await PlacesAsync());
    }

    private static string TypeOf(int at) => at % 2 == 0 ? "Single" : "Double";

    private static int LevelOf(int at) => 8 + at / 2 % 16;

    private async Task SeedChartsAsync(int many)
    {
        await fixture.Seed.SeedPhoenix2ChartAsync("Another", 20, "Double");
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        foreach (var part in Enumerable.Range(0, many).Chunk(200))
            await database.Database.ExecuteSqlRawAsync("DECLARE @song uniqueidentifier, @chart uniqueidentifier;" + string.Concat(part.Select(at => $"""
                SELECT @song = NEWID(), @chart = NEWID();
                INSERT INTO [scores].[Song] ([Id], [Name], [ImagePath], [Type], [Duration]) VALUES (@song, 'Song {at}', 'https://e2e-files.invalid/{at}.png', 'Arcade', 1200000000);
                INSERT INTO [scores].[Chart] ([Id], [SongId], [OriginalMixId], [Level], [Type]) VALUES (@chart, @song, '{E2ESeedData.Phoenix2MixId}', {LevelOf(at)}, '{TypeOf(at)}');
                INSERT INTO [scores].[ChartMix] ([Id], [ChartId], [MixId], [Level]) VALUES (NEWID(), @chart, '{E2ESeedData.Phoenix2MixId}', {LevelOf(at)});
                """)));
    }

    private async Task SeedLastImportAsync()
    {
        var started = new DateTimeOffset(new DateTime(2026, 9, 1, 12, 0, 0, DateTimeKind.Local));
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlAsync($"INSERT INTO [scores].[ImportResult] ([Id], [UserId], [MixId], [Kind], [StartedAt], [FinishedAt], [Outcome], [ScoreCount]) VALUES (NEWID(), {_player}, {E2ESeedData.Phoenix2MixId}, 'Standard', {started}, {started.AddMinutes(1)}, 'Completed', 41)");
    }

    private static Task<int> LitAsync(IPage page) => page.EvaluateAsync<int>("() => [...document.querySelectorAll('[data-sn-live] .piu-skyline .own > i')].filter(light => light.style.visibility === 'inherit').length");

    private Task<PagePlaces.Place[]> PlacesAsync() => PagePlaces.OfEverythingInAsync(_page, ".sn-all", ".plot, img, svg, .piu-jacket, .peers > button, [data-sn-offline]");
}
