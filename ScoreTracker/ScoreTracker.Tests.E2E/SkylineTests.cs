using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SkylineTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int Sessions = 5;
    private const int MostQuestions = 13;
    private const string BlazorItself = "**/_framework/blazor.web*.js";
    private const string LosesItsPlaceUntilTheTowersHaveTheirHeight = """
        addEventListener('DOMContentLoaded', () => new MutationObserver((_, seen) => {
          if (document.querySelector('[data-sn-first]')) return;
          seen.disconnect(); scrollTo(0, 0);
        }).observe(document.body, { childList: true, subtree: true }));
        """;

    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private readonly List<Guid> _sessions = [];
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private string Address => $"/Player/{_player}/Sessions";

    private ILocator Title => _page.Locator("h1");

    private ILocator Total => _page.Locator("[data-sn-total]");

    private ILocator Bars => _page.Locator(".piu-strip .bars");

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
            _sessions.Add(session);
        }

        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 15_000 + Sessions * 10, singlesLevel: 1);
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheFirstResponseHoldsThePageAndAsksLittleAndNotToBeListed(bool isTheirs)
    {
        var cookies = new HttpClientHandler();
        cookies.CookieContainer.Add(new Uri(fixture.BaseUrl), new System.Net.Cookie(ShellModelFactory.MixCookieName, $"{MixEnum.Phoenix2}"));
        using var reader = new HttpClient(cookies) { BaseAddress = new Uri(fixture.BaseUrl) };
        if (isTheirs) await reader.PostAsync("/Login/Dev", new FormUrlEncodedContent([new("userId", $"{_player}")]));
        await reader.GetAsync(Address);

        HttpResponseMessage answer = null!;
        var asked = await fixture.Statements.During(async () => answer = await reader.GetAsync(Address));

        var page = WebUtility.HtmlDecode(await answer.Content.ReadAsStringAsync());
        Assert.All(["Session 5, ", "5 new passes", "15,050", "Single 15: 5 passed, 1 new", "<b data-sn-total>15</b>", "Song 4 0", "The first Single 19 on Phoenix 2.", "The most of any session so far. The first Single 19 on Phoenix 2, Song 4 4.", "What it built on", "New hardest", "All 5 sessions together", "Phoenix 2, play session."], words => Assert.Contains(words, page));
        Assert.Equal(["noindex"], answer.Headers.GetValues("X-Robots-Tag"));
        Assert.True(asked.Count is > 0 and <= MostQuestions, string.Join(Environment.NewLine, asked));
    }

    [Fact]
    [Trait("Verifies", "SESSION-025")]
    public async Task WithoutAConnectionTheBarsArePulledAndLettingGoOpensThatSession()
    {
        await _page.RouteAsync(BlazorItself, route => route.AbortAsync());
        await _page.GotoAsync(Address);
        await Expect(Total).ToHaveTextAsync("15");

        await PullToAsync(4, 1);
        await Expect(Total).ToHaveTextAsync("3");
        await Expect(_page.Locator("[data-sn-top]")).ToHaveAttributeAsync("data-sn-pulled", "");
        await Expect(_page.Locator(".piu-strip .say")).ToHaveTextAsync(new Regex("^Session 2, .*: 2 new passes$", RegexOptions.None, AMoment));
        await _page.Mouse.UpAsync();

        await Expect(_page).ToHaveURLAsync(new Regex($"session={_sessions[1]}$", RegexOptions.None, AMoment));
        await Expect(Title).ToContainTextAsync("Session 2, ");
        await _page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Session after" }).ClickAsync();
        await Expect(Title).ToContainTextAsync("Session 3, ");
    }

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

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(1280, 400)]
    [InlineData(390, 500)]
    public async Task APageScrolledDownStaysThereWhenTheLivePageTakesItsPlace(int wide, int high)
    {
        await _page.AddInitScriptAsync(LosesItsPlaceUntilTheTowersHaveTheirHeight);
        var mayComeUp = await OpenWithoutTheLivePageAsync(wide, high);
        var down = await _page.EvaluateAsync<double>("() => { scrollTo(0, document.documentElement.scrollHeight); return scrollY; }");
        var before = await PlacesAsync();

        mayComeUp.SetResult();
        await LiveAsync();

        await Expect(_page.Locator("[data-sn-first]")).ToHaveCountAsync(0);
        Assert.NotEqual(0, down);
        Assert.Equal(down, await _page.EvaluateAsync<double>("() => scrollY"));
        PagePlaces.NothingMoved(before, await PlacesAsync());
    }

    [Theory]
    [Trait("Verifies", "SESSION-028")]
    [Trait("Verifies", "LANG-010")]
    [InlineData("en-US", 390)]
    [InlineData("ko-KR", 390)]
    [InlineData("ko-KR", 360)]
    [InlineData("ja-JP", 360)]
    [InlineData("en-ZW", 390)]
    public async Task OnThePhoneOfAPlayerOfEveryLevelATowersNameStaysUnderIt(string language, int wide)
    {
        var night = FirstNight.AddDays(Sessions * 2);
        var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, night.AddMinutes(30), 16);
        foreach (var level in Enumerable.Range(10, 17)) await fixture.Seed.SeedJournalRowAsync(_player, await fixture.Seed.SeedPhoenix2ChartAsync($"Every level {level}", level, "Double"), night, 960_000, "SuperbGame", level > 24, session, mix: MixEnum.Phoenix2);
        foreach (var players in new[] { 2, 3 }) await fixture.Seed.SeedJournalRowAsync(_player, await fixture.Seed.SeedPhoenix2ChartAsync($"Together {players}", players, "CoOp"), night, 960_000, "SuperbGame", false, session, mix: MixEnum.Phoenix2);
        await _browser.AddCookiesAsync([new Microsoft.Playwright.Cookie { Name = ".AspNetCore.Culture", Value = $"c={language}|uic={language}", Url = fixture.BaseUrl }]);
        await _page.SetViewportSizeAsync(wide, 844);
        await _page.GotoAsync(Address);
        await Expect(_page.Locator("[data-sn-first]")).ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        var named = _page.Locator("[data-sn-live] .piu-skyline .street:last-child .sign > b");
        await Expect(named).ToHaveCountAsync(2);

        var sticksOut = await named.EvaluateAllAsync<double[]>("""
            names => names.map(name => {
              const words = document.createRange(); words.selectNodeContents(name); const [it, under] = [words, name.closest('.tower')].map(part => part.getBoundingClientRect());
              return Math.max(under.left - it.left, it.right - under.right);
            })
            """);

        Assert.All(sticksOut, by => Assert.InRange(by, double.MinValue, 1));
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    [Trait("Verifies", "SESSION-029")]
    public async Task OnTheLivePageTheSessionLetGoOfIsShownInPlace()
    {
        await _page.GotoAsync(Address);
        await LiveAsync();
        await _page.EvaluateAsync("() => { window.isTheSamePage = true; }");

        await PullToAsync(4, 1);
        await _page.Mouse.UpAsync();

        await Expect(Title).ToContainTextAsync("Session 2, ");
        await Expect(_page).ToHaveURLAsync(new Regex($"session={_sessions[1]}$", RegexOptions.None, AMoment));
        await Expect(Total).ToHaveTextAsync("3");
        await Expect(_page.Locator("[data-sn-top]")).Not.ToHaveAttributeAsync("data-sn-pulled", "");
        Assert.True(await _page.EvaluateAsync<bool>("() => window.isTheSamePage"));

        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Latest" }).ClickAsync();
        await Expect(Title).ToContainTextAsync("Session 5, ");
        await Expect(_page.Locator(".piu-strip input")).ToHaveValueAsync("4");
    }

    [Theory]
    [Trait("Verifies", "SESSION-029")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheTowersArePlayedFromTheFirstSessionToTheOneShown(bool isLive)
    {
        if (!isLive) await _page.RouteAsync(BlazorItself, route => route.AbortAsync());
        await _page.GotoAsync($"{Address}?session={_sessions[3]}");
        if (isLive) await LiveAsync();
        await _page.EvaluateAsync("""
            () => {
              window.totals = []; const total = document.querySelector('[data-sn-total]');
              new MutationObserver(() => totals.push(total.textContent)).observe(total, { characterData: true, childList: true, subtree: true });
            }
            """);

        await _page.Locator("[data-sn-play]").ClickAsync();
        await Expect(_page.Locator("[data-sn-stop]")).ToBeVisibleAsync();
        await Expect(_page.Locator("[data-sn-play]")).ToBeVisibleAsync();

        Assert.Equal(["1", "3", "6", "10"], await _page.EvaluateAsync<string[]>("() => totals"));
        await Expect(Title).ToContainTextAsync("Session 4, ");
        await Expect(_page.Locator(".piu-strip .say")).ToHaveTextAsync("Press or drag to go back");
        if (!isLive) return;

        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Session after" }).ClickAsync();
        await Expect(_page.Locator(".piu-strip input")).ToHaveValueAsync("4");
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

    private async Task PullToAsync(int from, int to)
    {
        var bars = (await Bars.BoundingBoxAsync())!;
        float Across(int at) => bars.X + bars.Width / Sessions * (at + .5f);
        await _page.Mouse.MoveAsync(Across(from), bars.Y + bars.Height / 2);
        await _page.Mouse.DownAsync();
        await _page.Mouse.MoveAsync(Across(to), bars.Y + bars.Height / 2, new MouseMoveOptions { Steps = 5 });
    }

    private Task<PagePlaces.Place[]> PlacesAsync() => PagePlaces.OfEverythingInAsync(_page, ".sn-all", ".plot, img, svg, .piu-jacket, .peers > button");
}
