using System.Net;
using System.Text;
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
    private const string Overview = "/Leaderboards";
    private const string Rankings = "/Leaderboards/Rankings";
    private const string Challenges = "/Leaderboards/Challenges";
    private const string Numbers = "/Leaderboards/Numbers";
    private const string HowItsCounted = "/Leaderboards/HowItsCounted";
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
    [Trait("Verifies", "SEO-019")]
    [Trait("Verifies", "SEO-001")]
    [Trait("Verifies", "SEO-003")]
    public async Task EachPageNamesItselfInItsFirstResponseAndTheNumbersOwnPagesDoNot()
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");

        foreach (var (address, title) in new[]
                 {
                     (Overview, "Leaderboards"), (Rankings, "Rankings — Leaderboards"),
                     (Challenges, "Weekly & Daily — Leaderboards"), (Numbers, "By the Numbers — Leaderboards"),
                     (HowItsCounted, "How It's Counted — Leaderboards")
                 })
        {
            var html = await FirstResponse(address);
            Assert.Contains($"<title>{title} | PIU Scores</title>", html);
            Assert.Contains($"property=\"og:title\" content=\"{title}\"", html);
            Assert.Contains("name=\"description\" content=\"Where everyone who records their scores here stands, on every board.\"", html);
            Assert.Contains($"rel=\"canonical\" href=\"https://piuscores.arroweclip.se{address}\"", html);
        }

        Assert.Contains("<title>PIU Scores</title>", await FirstResponse(Numbers + "/Arrows"));
    }

    private async Task<string> FirstResponse(string address)
    {
        return WebUtility.HtmlDecode(await (await _page.APIRequest.GetAsync(_fixture.BaseUrl + address)).TextAsync());
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-002")]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task WhileItIsHiddenNobodyButTheOwnerMeetsIt()
    {
        await SignInAs(_players[0]);
        var addresses = new[] { Numbers + "/Arrows", Numbers, HowItsCounted, Rankings, Challenges, Overview };
        var hidden = new List<IAPIResponse>();
        foreach (var address in addresses) hidden.Add(await _page.APIRequest.GetAsync(_fixture.BaseUrl + address));
        var missing = await _page.APIRequest.GetAsync(_fixture.BaseUrl + "/this-route-does-not-exist");

        foreach (var page in hidden)
        {
            Assert.Equal((int)HttpStatusCode.NotFound, page.Status);
            Assert.Contains("nf-miss", await page.TextAsync());
            Assert.Contains("<title>PIU Scores</title>", await page.TextAsync());
            Assert.DoesNotContain("property=\"og:title\"", await page.TextAsync());
        }

        foreach (var page in hidden.Append(missing).Append(await _page.APIRequest.GetAsync(_fixture.BaseUrl + "/TierLists")))
        {
            var html = await page.TextAsync();
            Assert.DoesNotMatch("(?i)PIU Scores Leaderboards|[\"'(/]Leaderboards/",
                addresses.Aggregate(html, (text, address) => text.Replace(address, "")));
            Assert.DoesNotContain("href=\"/Leaderboards", html);
        }

        Assert.DoesNotContain("/Leaderboards/", await (await _page.APIRequest.GetAsync(_fixture.BaseUrl + "/sitemap.xml")).TextAsync());

        await SignInAs(await _fixture.Seed.SeedOwnerAsync());

        foreach (var address in addresses)
            Assert.Equal((int)HttpStatusCode.OK, (await _page.APIRequest.GetAsync(_fixture.BaseUrl + address)).Status);
        await _page.GotoAsync("/TierLists");
        await Expect(_page.Locator($"[data-panel=bar] [data-panel=pages] a[href='{Overview}']")).ToHaveCountAsync(1);
        await Expect(_page.Locator($"[data-panel=bar] [data-panel=pages] a[href='{Challenges}']")).ToHaveCountAsync(1);
        await Expect(_page.Locator($"[data-panel=bar] [data-panel=pages] a[href='{Numbers}']")).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData(1180, 844)]
    [InlineData(390, 844)]
    [Trait("Verifies", "BOARDS-001")]
    [Trait("Verifies", "BOARDS-020")]
    [Trait("Verifies", "BOARDS-021")]
    [Trait("Verifies", "BOARDS-022")]
    [Trait("Verifies", "PAGE-002")]
    public async Task TheOverviewArrivesFinishedAndALineOpensItsBoard(int width, int height)
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        await _fixture.Seed.SeedNumberAsync(_players[0], "WeeklyCharts", 2_182.4, 2, onMonday: 968);
        await _fixture.Seed.SeedNumberAsync(_players[1], "WeeklyCharts", 1_500, 2, onMonday: 1_500);
        await _fixture.Seed.SeedNumberAsync(_players[0], "TimePlayed", 90 * 60);
        await _page.SetViewportSizeAsync(width, height);

        var html = WebUtility.HtmlDecode(await (await _page.APIRequest.GetAsync(_fixture.BaseUrl + Overview)).TextAsync());
        Assert.Contains("Who Leads", html);
        Assert.Equal(new[] { Rankings, Rankings + "?b=comp", Challenges },
            Regex.Matches(html, "<a class=\"lb-lead [^>]*href=\"([^\"]+)\"").Select(m => m.Groups[1].Value));
        Assert.Single(Regex.Matches(html, "class=\"lb-climb "));
        Assert.Contains("1h+", html);

        await SignInAs(_players[54]);
        await _page.GotoAsync(Overview);
        await Expect(_page).ToHaveTitleAsync("Overview · PIU Scores Leaderboards",
            new PageAssertionsToHaveTitleOptions { Timeout = 60_000 });
        var lines = _page.Locator("a.lb-lead");
        await Expect(lines.Nth(0).Locator(".lb-lead-you b")).ToHaveTextAsync("#55");
        await Expect(lines.Nth(2).Locator(".lb-lead-you")).ToHaveTextAsync("Not on it yet");
        await Expect(_page.Locator(".lb-climb")).ToContainTextAsync("Player01");
        await Expect(_page.Locator(".lb-lead-head")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = width > 620 });
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));

        await lines.Nth(1).ClickAsync();
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Rankings + "?b=comp");
        await Expect(_page.Locator(".cld-standing-place")).ToHaveTextAsync("#55 of 60");

        await _page.GotoAsync("/Mix/Set?mix=XX&redirectUrl=" + Uri.EscapeDataString(Overview));
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Rankings);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-001")]
    [Trait("Verifies", "BOARDS-010")]
    [Trait("Verifies", "BOARDS-018")]
    [Trait("Verifies", "BOARDS-019")]
    [Trait("Verifies", "PAGE-002")]
    public async Task WeeklyAndDailyArrivesFinishedAndARowOpensToItsWeeks()
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        var today = DateTimeOffset.UtcNow.AddHours(-5).Date;
        var monday = new DateTimeOffset(today.AddDays(-(((int)today.DayOfWeek + 6) % 7)).AddHours(5), TimeSpan.Zero);
        await _fixture.Seed.SeedWeeklyChartAsync(_chartId, monday.AddDays(7));
        await _fixture.Seed.SeedWeeklyEntryAsync(_players[0], _chartId, 985_000);
        await _fixture.Seed.SeedFinishedWeeklyEntryAsync(_players[0], _chartId, monday.AddSeconds(7), 950_000);
        await _fixture.Seed.SeedNumberAsync(_players[0], "WeeklyCharts", 2_182.4, 2, onMonday: 968);
        await _fixture.Seed.SeedNumberAsync(_players[0], "BestWeek", 1_214.4);
        await _fixture.Seed.SeedNumberAsync(_players[1], "WeeklyCharts", 1_500, 2, onMonday: 1_500);

        var html = await (await _page.APIRequest.GetAsync(_fixture.BaseUrl + Challenges)).TextAsync();
        Assert.Equal(2, Regex.Matches(html, "class=\"olb-grid-row").Count);
        Assert.Contains("2 of 2", html);
        Assert.DoesNotContain("class=\"lb-now\"", html);

        await SignInAs(_players[0]);
        await _page.GotoAsync(Challenges);
        await Expect(_page).ToHaveTitleAsync("Weekly & Daily · PIU Scores Leaderboards",
            new PageAssertionsToHaveTitleOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".lb-now span").First).ToHaveTextAsync("This week: 1 of 4 counted · 1,214.40");
        await Expect(_page.Locator(".lb-place")).ToHaveTextAsync(new[] { new Regex(@"#1\s*▲1"), new Regex(@"#2\s*▼1") });
        await Expect(_page.Locator("html[data-open-rows-ready]")).ToHaveCountAsync(1,
            new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });

        await _page.Locator("[data-open-row]").First.ClickAsync();

        var weeks = _page.Locator(".olb-grid-row:has-text('Player01') + .lb-open .lb-week");
        await Expect(weeks).ToHaveCountAsync(2, new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });
        await Expect(weeks.Nth(0)).ToContainTextAsync("live now");
        await Expect(weeks.Nth(0).Locator(".lb-week-sum")).ToHaveTextAsync("1,214.40");
        await Expect(weeks.Nth(1)).ToContainTextAsync("1 played");

        await _page.Locator(".lb-seg a", new PageLocatorOptions { HasText = "Daily Step" }).ClickAsync();
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Challenges + "?b=daily");
        await Expect(_page.Locator(".lb-nobody")).ToHaveTextAsync("Nobody is on this board yet.");

        await _page.GotoAsync("/Mix/Set?mix=XX&redirectUrl=" + Uri.EscapeDataString(Challenges));
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Rankings);
        await Expect(_page.Locator(".olb-section-nav a")).ToHaveCountAsync(1);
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

    [Theory]
    [InlineData(1180, 844)]
    [InlineData(390, 844)]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "NUMBERS-013")]
    public async Task MostTriesNamesItsChartAtEveryWidthAndPressingItOpensTheDialog(int width, int height)
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        await _page.SetViewportSizeAsync(width, height);
        await _fixture.Seed.SeedNumberAsync(_players[0], "Plays", 311, 311);
        await _fixture.Seed.SeedNumberAsync(_players[0], "MostTries", 64, 64, chartId: _chartId);
        var phone = width < 500;

        await _page.GotoAsync(Numbers + "/Tries");

        await Expect(_page.Locator(".olb-grid-row .lb-sub")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = phone });
        await Expect(_page.Locator(".olb-grid-row .lb-chart")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = !phone });
        await Expect(_page.Locator("html[data-open-rows-ready]")).ToHaveCountAsync(1,
            new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await _page.Locator(phone ? ".lb-sub [data-open-chart]" : ".lb-chart").ClickAsync();
        await Expect(_page.Locator(".chart-details-dialog")).ToContainTextAsync("Napalm",
            new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + Numbers + "/Tries");

        foreach (var address in new[] { Numbers + "/Tries", HowItsCounted, Numbers })
        {
            await _page.GotoAsync(address);
            Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
        }

        await Expect(_page.Locator(".lb-card .lb-two")).ToHaveCSSAsync("overflow", "visible");
    }

    [Theory]
    [InlineData(1180, 844)]
    [InlineData(390, 844)]
    [Trait("Verifies", "PLAYER-015")]
    [Trait("Verifies", "PLAYER-016")]
    public async Task APrivatePlayersPageShowsYouTheirPlacesAndOnlyThemTheirNumbers(int width, int height)
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        await _page.SetViewportSizeAsync(width, height);
        var hidden = await _fixture.Seed.SeedUserAsync("HiddenOne", isPublic: false);
        await _fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix, hidden, 20_000);
        await _fixture.Seed.SeedRivalAsync(_players[0], hidden);
        await _fixture.Seed.SeedNumberAsync(hidden, "Plays", 31_104, 31_104);
        await _fixture.Seed.SeedNumberAsync(hidden, "MostPlayedChart", 27_381, 27_381, chartId: _chartId);
        var received = new List<string>();
        _page.WebSocket += (_, socket) => socket.FrameReceived += (_, frame) =>
            received.Add(frame.Text ?? Encoding.UTF8.GetString(frame.Binary ?? Array.Empty<byte>()));

        async Task Open()
        {
            await _page.GotoAsync($"/Player/{hidden}");
            await Expect(_page.Locator("[data-testid=player-boards] .cmp-tile-num").First).ToHaveTextAsync("#1",
                new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
            Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
        }

        bool Sent(string figure) => received.Any(frame => frame.Contains(figure, StringComparison.Ordinal));

        await SignInAs(_players[0]);
        await Open();
        await Expect(_page.GetByText("Folder Completion")).ToBeVisibleAsync();
        await Expect(_page.Locator("[data-testid=player-numbers]")).ToHaveCountAsync(0);
        Assert.True(Sent("20,000"));
        Assert.False(Sent("31,104"));
        Assert.False(Sent("27,381"));

        await SignInAs(hidden);
        await Open();
        await Expect(_page.Locator("[data-testid=player-numbers]")).ToContainTextAsync("31,104+");
        Assert.True(Sent("31,104"));
        await _page.Locator("button.lb-moment").ClickAsync();
        await Expect(_page.Locator(".chart-details-dialog")).ToContainTextAsync("Napalm",
            new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
    }
}
