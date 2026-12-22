using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class LeaderboardsTests : IAsyncLifetime
{
    private const string Rankings = "/Leaderboards/Rankings";

    private readonly E2EAppFixture _fixture;
    private readonly List<Guid> _players = new();
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _chartId;

    public LeaderboardsTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _chartId = await _fixture.Seed.SeedPhoenixChartAsync("Napalm", 22, "Single");
        for (var i = 1; i <= 60; i++)
        {
            _players.Add(await _fixture.Seed.SeedUserAsync($"Player{i:00}"));
            await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix, _players[^1], 10_000 - i);
        }

        await _fixture.Seed.SeedPhoenixScoreAsync(_players[0], _chartId, 985_000);
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SignInAs(Guid userId)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            userId.ToString());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-001")]
    [Trait("Verifies", "BOARDS-008")]
    [Trait("Verifies", "PAGE-002")]
    public async Task TheFirstResponseHoldsTheFinishedBoard()
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");

        var html = await (await _page.APIRequest.GetAsync(_fixture.BaseUrl + Rankings)).TextAsync();

        Assert.Equal(50, Regex.Matches(html, "class=\"olb-grid-row").Count);
        Assert.Contains("Player50", html);
        Assert.DoesNotContain("Player51", html);
        Assert.Contains("60 players", html);
        Assert.Contains("--mud-palette-primary", html);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-002")]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task WhileItIsHiddenNobodyButTheOwnerMeetsIt()
    {
        await SignInAs(_players[0]);
        var hidden = await _page.APIRequest.GetAsync(_fixture.BaseUrl + Rankings);
        var missing = await _page.APIRequest.GetAsync(_fixture.BaseUrl + "/this-route-does-not-exist");

        Assert.Equal((int)HttpStatusCode.NotFound, hidden.Status);
        Assert.Contains("nf-miss", await hidden.TextAsync());
        foreach (var page in new[] { hidden, missing, await _page.APIRequest.GetAsync(_fixture.BaseUrl + "/TierLists") })
            Assert.DoesNotMatch("(?i)PIU Scores Leaderboards|[\"'(/]Leaderboards/", (await page.TextAsync()).Replace(Rankings, ""));
        Assert.DoesNotContain("/Leaderboards/", await (await _page.APIRequest.GetAsync(_fixture.BaseUrl + "/sitemap.xml")).TextAsync());

        await SignInAs(await _fixture.Seed.SeedOwnerAsync());

        Assert.Equal((int)HttpStatusCode.OK, (await _page.APIRequest.GetAsync(_fixture.BaseUrl + Rankings)).Status);
        await _page.GotoAsync("/TierLists");
        await Expect(_page.Locator($".top-nav a[href='{Rankings}']")).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-001")]
    [Trait("Verifies", "BOARDS-010")]
    public async Task ARowOpensBeneathItselfOverTheLiveConnectionAndItsChartOpensTheDialog()
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        await _page.GotoAsync(Rankings);
        await Expect(_page).ToHaveTitleAsync("Rankings · PIU Scores Leaderboards",
            new PageAssertionsToHaveTitleOptions { Timeout = 60_000 });
        await Expect(_page.Locator("html[data-open-rows-ready]")).ToHaveCountAsync(1,
            new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        var opener = _page.Locator("[data-open-row]").First;

        await opener.ClickAsync();

        var opened = _page.Locator(".olb-grid-row:has-text('Player01') + .lb-open");
        await Expect(opened.Locator(".lb-foot")).ToHaveTextAsync("Their top 1 of 1, by what each adds.",
            new LocatorAssertionsToHaveTextOptions { Timeout = 30_000 });
        await Expect(opener).ToHaveAttributeAsync("aria-expanded", "true");
        await opened.Locator(".tier-chart-card").ClickAsync();
        await Expect(_page.Locator(".chart-details-dialog")).ToContainTextAsync("Napalm",
            new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
        await _page.Locator(".chart-details-dialog")
            .GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Close" }).ClickAsync();
        await Expect(_page.Locator(".chart-details-dialog")).ToHaveCountAsync(0);

        await _page.Locator("[data-open-row]").Nth(1).ClickAsync();
        await Expect(_page.Locator(".olb-grid-row:has-text('Player02') + .lb-open")).ToHaveCountAsync(1);
        await opener.ClickAsync();

        await Expect(opened).ToHaveCountAsync(0);
        await Expect(opener).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(_page.Locator(".olb-grid-row:has-text('Player02') + .lb-open")).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData(1180, 844)]
    [InlineData(390, 844)]
    [Trait("Verifies", "BOARDS-006")]
    [Trait("Verifies", "BOARDS-007")]
    [Trait("Verifies", "BOARDS-008")]
    [Trait("Verifies", "BOARDS-009")]
    public async Task ThePagesTheSearchTheChipsAndTheJumpWork(int width, int height)
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        await _page.SetViewportSizeAsync(width, height);
        await SignInAs(_players[54]);
        await _page.GotoAsync(Rankings);

        await _page.Locator("a.cld-standing").ClickAsync();
        await Expect(_page.Locator("#you")).ToBeInViewportAsync();
        await Expect(_page.Locator("#you b").First).ToHaveTextAsync("#55");
        await Expect(_page.Locator(".olb-grid-row")).ToHaveCountAsync(10);

        await _page.Locator("input[name=find]").FillAsync("player07");
        await _page.Keyboard.PressAsync("Enter");
        await Expect(_page.Locator(".olb-grid-row")).ToHaveCountAsync(1);
        await Expect(_page.Locator(".olb-grid-row")).ToContainTextAsync("#7");
        await _page.Locator("input[name=find]").FillAsync("");
        await _page.Keyboard.PressAsync("Enter");
        await Expect(_page.Locator(".olb-grid-row")).ToHaveCountAsync(50);

        await _page.Locator(".cld-chip", new PageLocatorOptions { HasText = "Rivals" }).ClickAsync();
        await Expect(_page.Locator(".cld-standing-place")).ToHaveTextAsync("#1 of 1");
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Rankings + "?who=rivals");

        var phone = width < 500;
        await Expect(_page.Locator(".olb-grid-head").GetByText("PUMBILITY")).ToBeVisibleAsync();
        await Expect(_page.Locator(".olb-grid-head").GetByText("Comp Lv")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Visible = !phone });
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    public async Task APrivateRivalIsOnTheBoardForYouAndNotForAStranger()
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        var hidden = await _fixture.Seed.SeedUserAsync("HiddenOne", isPublic: false);
        await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix, hidden, 20_000);
        await _fixture.Seed.SeedRivalAsync(_players[0], hidden);

        await SignInAs(_players[0]);
        await _page.GotoAsync(Rankings);
        await Expect(_page.Locator(".olb-grid-row").First).ToContainTextAsync("HiddenOne");
        await Expect(_page.Locator(".cld-standing-place")).ToHaveTextAsync("#2 of 61");

        await SignInAs(_players[1]);
        await _page.GotoAsync(Rankings);
        await Expect(_page.Locator(".cld-standing-place")).ToHaveTextAsync("#2 of 60");
        Assert.DoesNotContain("HiddenOne", await _page.ContentAsync());
    }
}
