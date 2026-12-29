using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class LeaderboardsTests : IAsyncLifetime
{
    private const string Rankings = "/Leaderboards/Rankings";
    private const string Numbers = "/Leaderboards/Numbers";
    private const int RoomForAGradeAndAWholeScore = 112;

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
        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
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

    [Fact]
    [Trait("Verifies", "CBOARD-001")]
    public async Task WorldsAddressAndItsCardLeadHereOnceForWhoeverTheSectionIsOnFor()
    {
        const string world = "/Community/Leaderboard?CommunityName=World";
        await _fixture.Seed.SeedToggleAsync("CommunityMap", "Dark");
        await _fixture.Seed.SeedWorldAsync(_players);
        await SignInAs(_players[0]);
        await _page.GotoAsync(world);
        await Expect(_page.Locator(".olb-grid-row")).ToHaveCountAsync(50,
            new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + world);

        await SignInAs(await _fixture.Seed.SeedOwnerAsync());
        await _page.GotoAsync("/Communities");
        await _page.Locator(".communities-world button").ClickAsync(new LocatorClickOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".lb-rows .olb-grid-row")).ToHaveCountAsync(50);
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Rankings);

        await _page.GotoAsync("/About");
        await _page.GotoAsync("/community/leaderboard?communityname=world&type=Singles");
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Rankings,
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".lb-rows .olb-grid-row")).ToHaveCountAsync(50);
        await _page.GoBackAsync();
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + "/About");
    }

    private async Task SeedStreakAsync(Guid userId, int plays)
    {
        await _fixture.Seed.SeedNumberAsync(userId, "Plays", plays, plays);
        await _fixture.Seed.SeedNumberAsync(userId, "LongestStreak", plays, plays);
        await _fixture.Seed.SeedNumberAsync(userId, "StreakLowestLevel", 22, plays);
        await _fixture.Seed.SeedNumberAsync(userId, "StreakHighestLevel", 22, plays);
        for (var i = 0; i < plays; i++)
            await _fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix, userId, _chartId, Guid.NewGuid(),
                new DateTimeOffset(2026, 12, 4, 20, 0, 0, TimeSpan.Zero).AddMinutes(3 * i), 996_000 + i, "SuperbGame",
                new JudgementCounts(990, 10, 0, 0, 0));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-010")]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "VISIBLE-003")]
    [Trait("Verifies", "PAGE-002")]
    public async Task AStreaksRowOpensToItsPlaysAndAPrivateRivalsNumbersCantBeAskedForEither()
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        var hidden = await _fixture.Seed.SeedUserAsync("HiddenOne", isPublic: false);
        await _fixture.Seed.SeedRivalAsync(_players[1], hidden);
        await SeedStreakAsync(_players[0], 14);
        await SeedStreakAsync(hidden, 5);
        await SignInAs(_players[1]);

        var html = await (await _page.APIRequest.GetAsync(_fixture.BaseUrl + Numbers)).TextAsync();
        Assert.Contains("≈ 14", WebUtility.HtmlDecode(html));
        Assert.DoesNotContain("HiddenOne", html);

        await _page.GotoAsync(Numbers);
        await _page.Locator("a.lb-card", new PageLocatorOptions { HasText = "Longest SSS+ Streak" }).ClickAsync();
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Numbers + "/Streak");
        await Expect(_page.Locator(".olb-grid-row")).ToHaveCountAsync(1);
        await Expect(_page.Locator("html[data-open-rows-ready]")).ToHaveCountAsync(1,
            new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        var opener = _page.Locator("[data-open-row]");

        await opener.ClickAsync();

        var plays = _page.Locator(".olb-grid-row:has-text('Player01') + .lb-open .tier-chart-card");
        await Expect(plays).ToHaveCountAsync(12, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
        await Expect(plays.First).ToContainTextAsync("996,000");
        await _page.Locator(".lb-more button").ClickAsync();
        await Expect(plays).ToHaveCountAsync(14);
        foreach (var width in new[] { 621, 1180 })
        {
            await _page.SetViewportSizeAsync(width, 844);
            Assert.True(await plays.First.EvaluateAsync<double>("tile => tile.getBoundingClientRect().width")
                        >= RoomForAGradeAndAWholeScore);
        }

        await opener.EvaluateAsync("(button, id) => button.setAttribute('data-open-row', id)", hidden.ToString());
        await opener.ClickAsync();
        var forged = _page.Locator($"#open-{hidden}");
        await Expect(forged.Locator(".lb-stickers")).ToHaveCountAsync(1);
        await Expect(forged.Locator(".mud-skeleton")).ToHaveCountAsync(0);
        await Expect(forged.Locator(".tier-chart-card")).ToHaveCountAsync(0);

        await _page.Locator(".lb-pick").SelectOptionAsync(new SelectOptionValue { Label = "Most Tries" });
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Numbers + "/Tries");
        await _page.GoBackAsync();
        await Expect(_page.Locator(".lb-pick")).ToHaveValueAsync(Numbers + "/Streak");
    }
}
