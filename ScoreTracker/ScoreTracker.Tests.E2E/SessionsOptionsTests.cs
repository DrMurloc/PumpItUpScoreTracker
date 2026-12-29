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
public sealed class SessionsOptionsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const float OnceImported = 120_000;
    private const string OldAddress = "/UploadPhoenixScores";

    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private string Address => $"/Player/{_player}/Sessions";

    private ILocator Options => _page.GetByRole(AriaRole.Dialog, new PageGetByRoleOptions { Name = "Import options" });

    private ILocator Bar => _page.Locator("[data-sn-live] .piu-importbar");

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

    [Theory]
    [Trait("Verifies", "IMPORT-003")]
    [Trait("Verifies", "SESSIMP-011")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheOldAddressOpensTheOptionsOnceAndBackStaysOnThePage(int wide, int high)
    {
        await SeedANightAsync();
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync("/About");

        await _page.GotoAsync(OldAddress);

        await Expect(Options.GetByRole(AriaRole.Heading, new LocatorGetByRoleOptions { Name = "Score check" })).ToBeVisibleAsync();
        await Expect(_page).ToHaveURLAsync(fixture.BaseUrl + Address);
        foreach (var fold in await Options.Locator("summary").AllAsync()) await fold.ClickAsync();
        await Expect(Options.Locator("details[open]")).ToHaveCountAsync(4);
        Assert.Equal(0, await Options.Locator(".body").EvaluateAsync<int>("body => body.scrollWidth - body.clientWidth"));
        Assert.Equal(0, await _page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - innerWidth"));

        await _page.GoBackAsync();
        await Expect(Options).ToBeHiddenAsync();
        await Expect(_page).ToHaveURLAsync(fixture.BaseUrl + Address);
        await _page.ReloadAsync();
        await Expect(Bar.Locator(".piu-btn")).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = OnceImported });
        await Expect(Options).ToBeHiddenAsync();

        await Bar.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import options" }).ClickAsync();
        await Expect(Options).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "IMPORT-001")]
    [Trait("Verifies", "IMPORT-003")]
    [InlineData(MixEnum.Phoenix2, true, OldAddress, true)]
    [InlineData(MixEnum.Phoenix, true, "/uploadphoenixscores/?from=discord", true)]
    [InlineData(MixEnum.Phoenix2, true, "/Login?returnUrl=%2FUploadPhoenixScores", true)]
    [InlineData(MixEnum.Rise, true, "/Mix/Set?mix=Phoenix2&redirectUrl=/UploadPhoenixScores", true)]
    [InlineData(MixEnum.Phoenix2, true, "/Mix/Set?mix=Rise&redirectUrl=/UploadPhoenixScores", false)]
    [InlineData(MixEnum.Rise, true, OldAddress, false)]
    [InlineData(MixEnum.RiseArcade, true, OldAddress, false)]
    [InlineData(MixEnum.XX, true, OldAddress, false)]
    [InlineData(MixEnum.Phoenix2, false, OldAddress, false)]
    public async Task EveryWayToTheOldAddressArrivesWhereItShould(MixEnum mix, bool isSignedIn, string way, bool leadsToThePage)
    {
        var cookies = new HttpClientHandler();
        cookies.CookieContainer.Add(new Uri(fixture.BaseUrl), new System.Net.Cookie(ShellModelFactory.MixCookieName, $"{mix}"));
        using var reader = new HttpClient(cookies) { BaseAddress = new Uri(fixture.BaseUrl) };
        if (isSignedIn) await reader.PostAsync("/Login/Dev", new FormUrlEncodedContent([new("userId", $"{_player}")]));

        var answer = await reader.GetAsync(way);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var arrived = answer.RequestMessage!.RequestUri!.PathAndQuery;
        Assert.Equal(leadsToThePage ? $"{Address}?options=open" : OldAddress, arrived);
    }

    private async Task SeedANightAsync()
    {
        var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, FirstNight.AddMinutes(30), 3);
        for (var play = 0; play < 3; play++)
            await fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix2, _player, await fixture.Seed.SeedPhoenix2ChartAsync($"Song {play}", 15 + play, play % 2 == 0 ? "Single" : "Double"), session, FirstNight.AddMinutes(play * 3), 960_000, "SuperbGame", new JudgementCounts(900, 20, 5, 1, 2, 400));
        await fixture.Seed.SeedMilestoneAsync(_player, session, FirstNight.AddMinutes(31), "PumbilityGain", 15_000, 15_010, mix: MixEnum.Phoenix2);
    }
}
