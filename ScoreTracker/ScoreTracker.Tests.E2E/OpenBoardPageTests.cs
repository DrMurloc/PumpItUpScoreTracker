using System.Text.RegularExpressions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class OpenBoardPageTests : IAsyncLifetime
{
    private const int MostForEverybody = 5;
    private const int MostForAReader = 8;
    private const int MostWithNothingInMemory = 9;

    private const string LastWeek = "/WeeklyCharts?week=2026-11-23";

    private static readonly DateTimeOffset LastRotation = new(2026, 11, 23, 5, 0, 6, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);
    private static readonly string[] Countries = ["Brazil", "Peru", "Korea"];

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;
    private Guid _napalm;
    private Guid _conflict;
    private IReadOnlyList<Guid> _others = [];

    public OpenBoardPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    private ILocator Form => _page.Locator("#wk-record:modal");

    private ILocator Said => _page.Locator(".piu-toast");

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _napalm = await _fixture.Seed.SeedPhoenixChartAsync("Napalm", 22, "Single");
        _conflict = await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Double");
        foreach (var chart in new[] { _napalm, _conflict }) await _fixture.Seed.SeedWeeklyChartAsync(chart, DateTimeOffset.UtcNow.AddDays(3));
        _player = await _fixture.Seed.SeedUserAsync("PLAYERONE");
        _others = await _fixture.Seed.SeedUsersAsync(Enumerable.Range(1, 12).Select(at => $"PLAYER{at}"));
        for (var at = 0; at < _others.Count; at++) await _fixture.Seed.SeedWeeklyEntryAsync(_others[at], at < 9 ? _napalm : _conflict, 990_000 - at * 1_000);
        await using (var context = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            context.Country.AddRange(Countries.Select(name => new CountryEntity { Name = name, ImagePath = $"https://e2e-files.invalid/{name}.png" }));
            await context.SaveChangesAsync();
            for (var at = 0; at < Countries.Length; at++)
            {
                var (id, country) = (_others[at], Countries[at]);
                await context.User.Where(user => user.Id == id).ExecuteUpdateAsync(user => user.SetProperty(each => each.CountryName, country));
            }
        }

        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-003")]
    public async Task TheFirstResponseHasEveryBoardWithAllItsRowsUnderTheHeadTheOldPageHas()
    {
        var before = await ResponseAsync();
        await ShowTheNewPageAsync();
        var after = await ResponseAsync();

        Assert.Equal(9 + 3, RowsOfTheWeek(after));
        foreach (var words in new[] { "Napalm", "Conflict", "990,000", "982,000", "979,000", "9 players", "3 players" }) Assert.Contains(words, after);
        Assert.Equal(HeadOf(before), HeadOf(after));
        Assert.Contains(HeadOf(after), line => line.Contains("2 Pump It Up challenge charts this week", StringComparison.Ordinal));
        Assert.Contains(HeadOf(after), line => line.Contains("application/ld+json", StringComparison.Ordinal) && line.Contains("Conflict", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-003")]
    [Trait("Verifies", "WEEKPAGE-009")]
    public async Task AFinishedWeekHasTheHeadAndTheListTheOldPageHas()
    {
        await FinishAWeekAsync();
        await _fixture.Seed.SeedDailyStepAsync(_conflict, DateTimeOffset.UtcNow.AddHours(5));
        var before = await ResponseAsync(LastWeek);

        await ShowTheNewPageAsync();
        var after = await ResponseAsync(LastWeek);

        Assert.Equal(HeadOf(before), HeadOf(after));
        Assert.Contains(HeadOf(after), line => line.Contains("og:image", StringComparison.Ordinal));
        Assert.Contains(HeadOf(after), line => line.Contains("application/ld+json", StringComparison.Ordinal) && line.Contains("Napalm", StringComparison.Ordinal) && !line.Contains("Conflict", StringComparison.Ordinal));
        Assert.Equal(3, RowsOfTheWeek(after));
        Assert.DoesNotContain("data-key=\"daily\"", after);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "WEEKPAGE-009")]
    public async Task TheSecondVisitToAFinishedWeekAsksTheDatabaseNothingButWhoTheReaderKnows(bool isSignedIn)
    {
        await FinishAWeekAsync();
        await ShowTheNewPageAsync();
        await KnowSomebodyAsync();
        if (isSignedIn) await SignInAsync();
        await ResponseAsync("/Privacy");

        var first = await _fixture.Statements.During(() => ResponseAsync(LastWeek));
        var second = await _fixture.Statements.During(() => ResponseAsync(LastWeek));

        Assert.Single(first, asked => asked.Contains("[UserWeeklyPlacing]", StringComparison.Ordinal) && asked.Contains("[Score]", StringComparison.Ordinal));
        Assert.Equal(isSignedIn ? 3 : 0, second.Count);
        Assert.All(second, asked => Assert.True(asked.Contains("[CommunityMembership]", StringComparison.Ordinal) || asked.Contains("[Rival]", StringComparison.Ordinal) || asked.Contains("[CountryName] =", StringComparison.Ordinal), asked));
        Assert.Equal(isSignedIn, (await ResponseAsync(LastWeek)).Contains("data-mark=\"you\"", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-023")]
    public async Task SomebodyWhoDeletesTheirEntriesIsGoneFromAFinishedWeekThatWasInMemory()
    {
        await FinishAWeekAsync();
        await ShowTheNewPageAsync();
        Assert.Contains("PLAYER1<", await ResponseAsync(LastWeek));
        await using var scope = _fixture.Site.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IBus>().Publish(new ContributionsDeletionRequestedEvent(_others[0], ContributionDeletionItems.WeeklyAndDailyStep));

        for (var i = 0; i < 100 && (await ResponseAsync(LastWeek)).Contains("PLAYER1<", StringComparison.Ordinal); i++) await Task.Delay(200);
        var after = await ResponseAsync(LastWeek);
        Assert.DoesNotContain("PLAYER1<", after);
        Assert.Equal(2, RowsOfTheWeek(after));
    }

    [Fact]
    [Trait("Verifies", "DAILY-007")]
    [Trait("Verifies", "WEEKPAGE-008")]
    public async Task RecordOnTheDailyStepEntersItAndComesBackToItsBoard()
    {
        await _fixture.Seed.SeedDailyStepAsync(_napalm, DateTimeOffset.UtcNow.AddHours(5));
        await _fixture.Seed.SeedDailyEntryAsync(_others[0], _napalm, 950_000);
        await ShowTheNewPageAsync();
        await SignInAsync();
        await _page.GotoAsync("/WeeklyCharts#daily");
        await ConnectedAsync();
        await Expect(Now).ToHaveAttributeAsync("data-key", "daily");

        await RecordAsync("Napalm", "960000");

        await Expect(Said).ToHaveTextAsync("960,000 is on the board, #1");
        var yours = Now.Locator("[data-mark=you]");
        await Expect(yours).ToContainTextAsync("960,000");
        await Expect(yours.Locator(".place")).ToHaveTextAsync("1");
        await Expect(Now).ToHaveAttributeAsync("data-key", "daily");
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?chart=daily$", RegexOptions.None, AMoment));
        await Expect(_page.Locator(".wk-boards [data-key=s22] .row")).ToHaveCountAsync(10);
        await Expect(_page.Locator(".wk-boards [data-key=s22] [data-mark=you] .piu-score")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    public async Task TheChartsNotYetFeaturedAreAskedForOnlyWhenSomebodyOpensThem()
    {
        await _fixture.Seed.SeedPhoenixChartAsync("Bee", 17, "Single");
        await ShowTheNewPageAsync();
        await _page.GotoAsync("/WeeklyCharts");
        await ConnectedAsync();
        var rows = _page.Locator("#wk-unseen [data-for] .piu-chartrow");
        await Expect(rows).ToHaveCountAsync(0);

        await _page.Locator(".wk-side .foot button").ClickAsync();

        await Expect(rows).ToHaveCountAsync(1);
        await Expect(rows).ToContainTextAsync("Napalm");
        await _page.Locator("#wk-unseen").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Previous: S17" }).ClickAsync();
        await Expect(rows).ToContainTextAsync("Bee");
        await rows.Locator("a").ClickAsync();
        await Expect(_page.Locator("h1")).ToContainTextAsync("Bee");
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-022")]
    public async Task ARecordedScoreComesBackToTheSameBoardInTheSameGroupAndIsThePlayersScoreNowhereElse()
    {
        await KnowSomebodyAsync();
        await ShowTheNewPageAsync();
        await SignInAsync();
        await _page.GotoAsync("/WeeklyCharts?who=rivals");
        await ConnectedAsync();
        await _page.Locator(".wk-side [data-key=d20]").ClickAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("chart=d20$", RegexOptions.None, AMoment));

        await RecordAsync("Conflict", "980500", "Broken");

        await Expect(Said).ToHaveTextAsync("980,500 is on the board, #1");
        var yours = Now.Locator("[data-mark=you]");
        await Expect(yours).ToContainTextAsync("Broken");
        await Expect(yours).ToContainTextAsync("2 overall");
        await Expect(Now).ToHaveAttributeAsync("data-key", "d20");
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?who=rivals&chart=d20$", RegexOptions.None, AMoment));
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(["RoughGame"], await context.Database.SqlQuery<string>($"SELECT [Plate] AS [Value] FROM [scores].[WeeklyUserEntry] WHERE [UserId] = {_player} AND [IsBroken] = 1 AND [Score] = 980500").ToArrayAsync());
        Assert.Equal(0, await context.Database.SqlQuery<int>($"SELECT (SELECT COUNT(*) FROM [scores].[PhoenixRecord] WHERE [UserId] = {_player}) + (SELECT COUNT(*) FROM [scores].[ScoreEventJournal] WHERE [UserId] = {_player}) AS [Value]").SingleAsync());
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-007")]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData("s22", "WeeklyTournamentChart", "WeeklyUserEntry", 0)]
    [InlineData("daily", "DailyStepChart", "DailyStepEntry", 1)]
    public async Task WhenAnotherChartHasTakenItsPlaceWhileTheFormWasOpenThePageDoesNotSayThatTheScoreIsOnTheBoard(string open, string charts, string entries, int kept)
    {
        var next = await _fixture.Seed.SeedPhoenixChartAsync("Bee", 22, "Single");
        await _fixture.Seed.SeedDailyStepAsync(_napalm, DateTimeOffset.UtcNow.AddHours(5));
        await ShowTheNewPageAsync();
        await SignInAsync();
        await _page.GotoAsync($"/WeeklyCharts?chart={open}");
        await ConnectedAsync();
        await OpenTheFormAsync("Napalm");
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlRawAsync($"UPDATE [scores].[{charts}] SET [ChartId] = @p0 WHERE [ChartId] = @p1", next, _napalm);

        await TypeAndSaveAsync("950000");

        await Expect(Now.Locator("h2")).ToContainTextAsync("Bee", new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await ConnectedAsync();
        await OpenTheFormAsync("Bee");
        await Expect(Said).ToHaveCountAsync(0);
        Assert.Equal(kept, await context.Database.SqlQueryRaw<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[{entries}] WHERE [UserId] = @p0", _player).SingleAsync());
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData(false, "/WeeklyCharts?chart=s22")]
    [InlineData(true, LastWeek)]
    public async Task ASignedOutVisitorAndAFinishedWeekHaveNoRecordAndAskedAllTheSameTheServerOpensNoFormAndLoadsThePageAgainForAPlayer(bool isSignedIn, string address)
    {
        var finished = await _fixture.Seed.SeedPhoenixChartAsync("Bee", 17, "Single");
        await _fixture.Seed.SeedFinishedWeeklyEntryAsync(_player, finished, LastRotation, 980_000);
        await ShowTheNewPageAsync();
        if (isSignedIn) await SignInAsync();
        await _page.AddInitScriptAsync("let made; Object.defineProperty(window, 'weeklyCharts', { get: () => made, set: given => { const { records } = given; given.records = piece => { window.server = piece; records(piece); }; made = given; } });");
        await _page.GotoAsync(address);
        await ConnectedAsync();

        await Expect(_page.Locator("[data-record]")).ToHaveCountAsync(0);
        await _page.EvaluateAsync("() => { document.documentElement.dataset.before = ''; }");
        const string ask = "server.invokeMethodAsync('Open', chart, false)";
        await _page.EvaluateAsync(isSignedIn ? $"chart => {{ {ask}; }}" : $"chart => {ask}", (isSignedIn ? finished : _napalm).ToString());

        await Expect(_page.Locator("html[data-before]")).ToHaveCountAsync(isSignedIn ? 0 : 1);
        await ConnectedAsync();
        await Expect(_page.Locator("#wk-record")).ToHaveCountAsync(0);
        if (!isSignedIn) return;
        await _page.EvaluateAsync("chart => server.invokeMethodAsync('Open', chart, false)", _napalm.ToString());
        await Expect(Form).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-001")]
    [Trait("Verifies", "WEEKPAGE-003")]
    public async Task OnceConnectedAChartsNameOpensItsDetailsAndWithTheLineDownEveryChartStillOpens()
    {
        await ShowTheNewPageAsync();
        await _page.GotoAsync("/WeeklyCharts?chart=s22");
        await ConnectedAsync();

        await Now.Locator("h2 > a").ClickAsync();
        await Expect(_page.Locator(".mud-dialog")).ToContainTextAsync("Napalm", new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?chart=s22$", RegexOptions.None, AMoment));
        await Expect(_page.Locator(".mud-dialog :focus")).ToHaveCountAsync(1);
        await _page.Keyboard.PressAsync("Escape");
        await Expect(_page.Locator(".mud-dialog")).ToHaveCountAsync(0);

        await _browser.SetOfflineAsync(true);
        await _page.Locator(".wk-side [data-key=d20]").ClickAsync();
        await Expect(Now).ToHaveAttributeAsync("data-key", "d20");
        await Expect(Now.Locator(".row")).ToHaveCountAsync(3);
        await Expect(_page).ToHaveURLAsync(new Regex("chart=d20$", RegexOptions.None, AMoment));
    }

    [Fact]
    public async Task ThePageAsksAtMostFiveThingsForEverybodyAndEightForWhoeverIsSignedInAndAllFlagsAtOnce()
    {
        await FinishAWeekAsync();
        await _fixture.Seed.SeedDailyStepAsync(_conflict, DateTimeOffset.UtcNow.AddHours(5));
        for (var at = 0; at < 3; at++) await _fixture.Seed.SeedDailyEntryAsync(_others[at], _conflict, 950_000 - at * 1_000);
        for (var day = 1; day <= 16; day++) await _fixture.Seed.SeedFinishedDailyStepAsync(_player, _napalm, LastRotation.AddDays(-day), 2, 900_000 + day);
        await KnowSomebodyAsync();
        await ShowTheNewPageAsync();

        var cold = await _fixture.Statements.During(() => ResponseAsync());
        Assert.Single(cold, asked => asked.Contains("[Country]", StringComparison.Ordinal));
        AssertAtMost(MostForEverybody, await _fixture.Statements.During(() => ResponseAsync()));

        await SignInAsync(_others[3]);
        await ResponseAsync();
        await SignInAsync();
        await ResponseAsync("/Privacy");
        _fixture.Site.GetRequiredService<IMemoryCache>().Remove(CacheKeys.Viewer("EFPlayerStatsRepository", MixEnum.Phoenix, SeasonId.AllTime, _player));
        var withNothingOfTheReadersInMemory = await _fixture.Statements.During(() => ResponseAsync());
        Assert.Single(withNothingOfTheReadersInMemory, asked => asked.Contains("[PlayerStats]", StringComparison.Ordinal));
        Assert.Single(withNothingOfTheReadersInMemory, asked => asked.Contains("PhoenixRecord", StringComparison.Ordinal));
        AssertAtMost(MostForAReader, withNothingOfTheReadersInMemory);

        var second = await _fixture.Statements.During(() => ResponseAsync());
        AssertAtMost(MostForAReader - 2, second);
        Assert.DoesNotContain(second, asked => asked.Contains("PhoenixRecord", StringComparison.Ordinal));
        Assert.Single(second, asked => asked.Contains("[User]", StringComparison.Ordinal));
        Assert.Equal(14, Regex.Count((await ResponseAsync()).Split("class=\"wk-steps\"")[1].Split("</section>")[0], "<li", RegexOptions.None, AMoment));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    public async Task TheMonthsEntriesAreReadOnceForAllItsBoardsAndThenComeFromMemory()
    {
        await FinishAWeekOfThisMonthAsync();
        await _fixture.Seed.SeedDailyStepAsync(_conflict, DateTimeOffset.UtcNow.AddHours(5));
        await KnowSomebodyAsync();
        await ShowTheNewPageAsync();
        await SignInAsync(_others[3]);
        await ResponseAsync();
        await SignInAsync();
        await ResponseAsync("/Privacy");
        var memory = _fixture.Site.GetRequiredService<IMemoryCache>();
        memory.Remove(CacheKeys.Viewer("EFPlayerStatsRepository", MixEnum.Phoenix, SeasonId.AllTime, _player));
        memory.Remove(CacheKeys.Mix("FinishedWeeks", MixEnum.Phoenix, "entries", ThisMonthsFirst.AddDays(7)));

        var withNothing = await _fixture.Statements.During(() => ResponseAsync("/WeeklyCharts?tab=month"));
        var again = await _fixture.Statements.During(() => ResponseAsync("/WeeklyCharts?tab=month"));

        Assert.Single(withNothing, IsFinishedWeeksEntries);
        AssertAtMost(MostWithNothingInMemory, withNothing);
        Assert.DoesNotContain(again, IsFinishedWeeksEntries);
        AssertAtMost(MostForAReader - 2, again);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task AFinishedWeekOfThisMonthCountsTheLiveWeekTooAndAsksOnlyForThatAndForNames(bool isSignedIn)
    {
        await FinishAWeekOfThisMonthAsync();
        await _fixture.Seed.SeedWeeklyEntryAsync(_others[11], await _fixture.Seed.SeedPhoenixChartAsync("Bee", 3, "CoOp"), 999_001);
        await KnowSomebodyAsync();
        await ShowTheNewPageAsync();
        if (isSignedIn) await SignInAsync();
        var week = $"/WeeklyCharts?tab=month&type=CoOp&week={ThisMonthsFirst.AddDays(7):yyyy-MM-dd}";
        await ResponseAsync(week);

        var page = "";
        var asked = await _fixture.Statements.During(async () => page = await ResponseAsync(week));

        Assert.Contains("Week 2 of the month · best 8 count", System.Net.WebUtility.HtmlDecode(page));
        Assert.Contains("999,001", page);
        Assert.DoesNotContain(asked, IsFinishedWeeksEntries);
        Assert.Single(asked, each => each.Contains("[WeeklyUserEntry]", StringComparison.Ordinal));
        AssertAtMost(isSignedIn ? 2 + 3 : 2, asked);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-019")]
    public async Task OnAWeeksSecondDayHowTheLastOneEndedIsReadOnceForEverybodyAndCostsTheNextReaderNothing()
    {
        var ends = DateTimeOffset.UtcNow.AddDays(6);
        await using (var context = await _fixture.DbContextFactory.CreateDbContextAsync())
            await context.Database.ExecuteSqlInterpolatedAsync($"UPDATE [scores].[WeeklyTournamentChart] SET [ExpirationDate] = {ends}");
        foreach (var (player, score) in new[] { (_others[0], 990_000), (_player, 980_000), (_others[1], 970_000) }) await _fixture.Seed.SeedFinishedWeeklyEntryAsync(player, _napalm, ends.AddDays(-7), score);
        await KnowSomebodyAsync();
        await ShowTheNewPageAsync();
        var signedOut = "";
        var visitor = await _fixture.Statements.During(async () => signedOut = await ResponseAsync());
        Assert.DoesNotContain("wk-last\"", signedOut);

        await SignInAsync(_others[0]);
        var first = await _fixture.Statements.During(() => ResponseAsync());
        await SignInAsync();
        await ResponseAsync("/Privacy");
        var mine = "";
        var next = await _fixture.Statements.During(async () => mine = await ResponseAsync());

        Assert.Single(visitor.Concat(first), IsFinishedWeeksEntries);
        Assert.DoesNotContain(next, IsFinishedWeeksEntries);
        AssertAtMost(MostForAReader, next);
        var line = mine.Split("class=\"wk-last\"")[1].Split("</a>")[0];
        Assert.Contains($"href=\"/WeeklyCharts?week={ends.AddDays(-7):yyyy-MM-dd}\"", line);
        Assert.Contains("#2 of 3", line);
        Assert.Contains("Napalm", line);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-013")]
    public async Task TheGroupsAreTheReadersOwnAndNeitherWorldNorAPrivatePlayersCountryIsAmongThem()
    {
        await KnowSomebodyAsync();
        await _fixture.Seed.SetPublicAsync(_others[4], false);
        await ShowTheNewPageAsync();
        await SignInAsync();

        await _page.GotoAsync("/WeeklyCharts?chart=s22");
        await Expect(_page.Locator(".wk-who a")).ToHaveTextAsync(["Everyone", "Rivals", "Example Crew", "Brazil", "People you know"]);
        await Expect(Now.Locator(".row:has-text('PLAYER5')")).ToHaveCountAsync(1);
        Assert.Equal("everyone", await Now.Locator(".row:has-text('PLAYER5')").GetAttributeAsync("data-whose"));

        await _browser.SetOfflineAsync(true);
        foreach (var (chip, players) in new[] { ("Rivals", new[] { "PLAYER2" }), ("Example Crew", ["PLAYER2", "PLAYER3"]), ("Brazil", ["PLAYER1"]), ("People you know", ["PLAYER1", "PLAYER2", "PLAYER3"]) })
        {
            await _page.Locator(".wk-who").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = chip }).ClickAsync();
            await Expect(Now.Locator(".row:not(.pinned):visible .piu-player > .name")).ToHaveTextAsync(players);
        }
    }

    private async Task KnowSomebodyAsync()
    {
        await _fixture.Seed.SeedRivalAsync(_player, _others[1]);
        await _fixture.Seed.SeedPrivateCommunityAsync("Example Crew", [_player, _others[1], _others[2]]);
        var home = await _fixture.Seed.SeedPrivateCommunityAsync("Brazil", [_player, _others[6]]);
        await _fixture.Seed.SeedWorldAsync([_player, .. _others]);
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlInterpolatedAsync($"UPDATE [scores].[Community] SET [IsRegional] = 1 WHERE [Id] = {home}");
        var fromBrazil = new[] { _player, _others[0], _others[4] };
        await context.User.Where(user => fromBrazil.Contains(user.Id)).ExecuteUpdateAsync(user => user.SetProperty(each => each.CountryName, "Brazil"));
    }

    private static void AssertAtMost(int most, IReadOnlyList<string> asked)
    {
        Assert.True(asked.Count <= most, $"{asked.Count} statements, {most} at most:{Environment.NewLine}{string.Join(Environment.NewLine, asked)}");
    }

    private static DateTimeOffset ThisMonthsFirst => new(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month, 1, 5, 0, 0, TimeSpan.Zero);

    private static bool IsFinishedWeeksEntries(string asked) => asked.Contains("[UserWeeklyPlacing]", StringComparison.Ordinal) && asked.Contains("[Score]", StringComparison.Ordinal);

    private static int RowsOfTheWeek(string html) => Regex.Count(html.Split("class=\"wk-month\"")[0], "<li class=\"row", RegexOptions.None, AMoment);

    private async Task FinishAWeekOfThisMonthAsync()
    {
        foreach (var (player, score) in new[] { (_others[0], 990_000), (_player, 980_000) }) await _fixture.Seed.SeedFinishedWeeklyEntryAsync(player, _napalm, ThisMonthsFirst.AddDays(7), score);
    }

    private async Task FinishAWeekAsync()
    {
        foreach (var (player, score) in new[] { (_others[0], 990_000), (_player, 980_000), (_others[1], 970_000) }) await _fixture.Seed.SeedFinishedWeeklyEntryAsync(player, _napalm, LastRotation, score);
    }

    private static string[] HeadOf(string html)
    {
        return Regex.Matches(html, "<title>[^<]*|<meta [^>]*>|<link rel=\"canonical\"[^>]*>|<script type=\"application/ld\\+json\">.*?</script>", RegexOptions.None, AMoment).Select(found => found.Value).ToArray();
    }

    private Task ShowTheNewPageAsync() => _fixture.Seed.SeedToggleAsync("OpenBoard", "Live");

    private async Task<string> ResponseAsync(string address = "/WeeklyCharts")
    {
        using var client = new HttpClient { BaseAddress = new Uri(_fixture.BaseUrl) };
        client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", (await _browser.CookiesAsync()).Select(cookie => $"{cookie.Name}={cookie.Value}")));
        return await client.GetStringAsync(address);
    }

    private async Task SignInAsync(Guid? player = null)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync("id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })", (player ?? _player).ToString());
    }

    private Task ConnectedAsync() => _page.WaitForFunctionAsync("() => ['data-week-ready', 'data-record-ready'].every(name => document.documentElement.hasAttribute(name))", null, new PageWaitForFunctionOptions { Timeout = 60_000 });

    private async Task RecordAsync(string song, string score, string result = "")
    {
        await OpenTheFormAsync(song);
        await Form.Locator("select").SelectOptionAsync(result);
        await TypeAndSaveAsync(score);
    }

    private async Task OpenTheFormAsync(string song)
    {
        await Now.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Record" }).ClickAsync();
        await Expect(Form.Locator("h2")).ToHaveTextAsync(song);
    }

    private async Task TypeAndSaveAsync(string score)
    {
        await Form.Locator(".digits > input").FillAsync(score);
        await Form.Locator("[type=submit]").ClickAsync();
    }
}
