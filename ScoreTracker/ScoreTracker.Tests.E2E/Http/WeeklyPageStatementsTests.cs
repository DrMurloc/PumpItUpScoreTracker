using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class WeeklyPageStatementsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int MostForEverybody = 5;
    private const int MostForAReader = 8;
    private const string TheWeek = "/WeeklyCharts";
    private const string AnotherPage = "/About";

    private static readonly DateTimeOffset LongAgo = new(2026, 11, 23, 5, 0, 6, TimeSpan.Zero);
    private static readonly string[] Countries = ["Brazil", "Peru", "Korea"];

    private HttpClient _visitor = null!;
    private HttpClient _reader = null!;
    private HttpClient _somebodyElse = null!;
    private Guid _player;
    private Guid _napalm;
    private Guid _conflict;
    private IReadOnlyList<Guid> _others = [];

    private static DateTimeOffset ThisMonthsSecondWeek => new DateTimeOffset(DateTimeOffset.UtcNow.Year, DateTimeOffset.UtcNow.Month, 1, 5, 0, 0, TimeSpan.Zero).AddDays(7);

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("OpenBoard", "Live");
        _napalm = await fixture.Seed.SeedPhoenixChartAsync("Napalm", 22, "Single");
        _conflict = await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Double");
        _player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        _others = await fixture.Seed.SeedUsersAsync(Enumerable.Range(1, 12).Select(at => $"PLAYER{at}"));
        for (var at = 0; at < _others.Count; at++) await fixture.Seed.SeedWeeklyEntryAsync(_others[at], at < 9 ? _napalm : _conflict, 990_000 - at * 1_000);
        await fixture.Seed.SeedCountriesAsync(Countries);
        for (var at = 0; at < Countries.Length; at++) await fixture.Seed.SeedHomeAsync(Countries[at], null, _others[at]);
        await KnowSomebodyAsync();
        (_visitor, _reader, _somebodyElse) = (fixture.NewVisitor(MixEnum.Phoenix), fixture.NewVisitor(MixEnum.Phoenix), fixture.NewVisitor(MixEnum.Phoenix));
        await _reader.SignInAsync(_player);
        await _somebodyElse.SignInAsync(_others[3]);
    }

    public Task DisposeAsync()
    {
        foreach (var browser in new[] { _visitor, _reader, _somebodyElse }) browser.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ThePageAsksAtMostFiveThingsForEverybodyAndEightForWhoeverIsSignedInAndAllFlagsAtOnce()
    {
        await SeedTheWeekAsync(DateTimeOffset.UtcNow.AddDays(3));
        for (var at = 0; at < 3; at++) await fixture.Seed.SeedDailyEntryAsync(_others[at], _conflict, 950_000 - at * 1_000);
        for (var day = 1; day <= 16; day++) await fixture.Seed.SeedFinishedDailyStepAsync(_player, _napalm, LongAgo.AddDays(-day), 2, 900_000 + day);

        Assert.Single(await AskedAsync(_visitor, TheWeek), asked => asked.Contains("[Country]", StringComparison.Ordinal));
        AssertAtMost(MostForEverybody, await AskedAsync(_visitor, TheWeek));

        await _somebodyElse.GetStringAsync(TheWeek);
        await _reader.GetStringAsync(AnotherPage);
        fixture.Site.GetRequiredService<IMemoryCache>().Remove(CacheKeys.Viewer("EFPlayerStatsRepository", MixEnum.Phoenix, SeasonId.AllTime, _player));
        var withNothingOfTheReadersInMemory = await AskedAsync(_reader, TheWeek);
        Assert.Single(withNothingOfTheReadersInMemory, asked => asked.Contains("[PlayerStats]", StringComparison.Ordinal));
        Assert.Single(withNothingOfTheReadersInMemory, asked => asked.Contains("PhoenixRecord", StringComparison.Ordinal));
        AssertAtMost(MostForAReader, withNothingOfTheReadersInMemory);

        var second = await AskedAsync(_reader, TheWeek);
        AssertAtMost(MostForAReader - 2, second);
        Assert.DoesNotContain(second, asked => asked.Contains("PhoenixRecord", StringComparison.Ordinal));
        Assert.Single(second, asked => asked.Contains("[User]", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("the week on its second day", MostForEverybody, MostForAReader - 2)]
    [InlineData("the month", MostForEverybody, MostForAReader - 2)]
    [InlineData("a finished week of this month", 2, 5)]
    [InlineData("a finished week", 0, 3)]
    public async Task OnceSomebodyHasOpenedItAFinishedWeeksEntriesComeFromMemory(string page, int mostForAVisitor, int mostForAReader)
    {
        await SeedTheWeekAsync(DateTimeOffset.UtcNow.AddDays(page == "the week on its second day" ? 6 : 3));
        var (address, finished) = page switch
        {
            "the week on its second day" => (TheWeek, DateTimeOffset.UtcNow.AddDays(-1)),
            "the month" => ($"{TheWeek}?tab=month", ThisMonthsSecondWeek),
            "a finished week of this month" => ($"{TheWeek}?tab=month&week={ThisMonthsSecondWeek:yyyy-MM-dd}", ThisMonthsSecondWeek),
            _ => ($"{TheWeek}?week={LongAgo:yyyy-MM-dd}", LongAgo)
        };
        foreach (var (player, score) in new[] { (_others[0], 990_000), (_player, 980_000), (_others[3], 970_000) }) await fixture.Seed.SeedFinishedWeeklyEntryAsync(player, _napalm, finished, score);
        await _visitor.GetStringAsync(AnotherPage);
        await _reader.GetStringAsync(AnotherPage);

        Assert.Single((await AskedAsync(_visitor, address)).Concat(await AskedAsync(_somebodyElse, address)), IsFinishedWeeksEntries);

        Assert.DoesNotContain(await AskedAsync(_reader, address), IsFinishedWeeksEntries);
        AssertAtMost(mostForAVisitor, await AskedAsync(_visitor, address));
        AssertAtMost(mostForAReader, await AskedAsync(_reader, address));
    }

    private static bool IsFinishedWeeksEntries(string asked) => asked.Contains("[UserWeeklyPlacing]", StringComparison.Ordinal) && asked.Contains("[Score]", StringComparison.Ordinal);

    private static void AssertAtMost(int most, IReadOnlyList<string> asked)
    {
        Assert.True(asked.Count <= most, $"{asked.Count} statements, {most} at most:{Environment.NewLine}{string.Join(Environment.NewLine, asked)}");
    }

    private Task<IReadOnlyList<string>> AskedAsync(HttpClient browser, string address) => fixture.Statements.During(() => browser.GetStringAsync(address));

    private async Task SeedTheWeekAsync(DateTimeOffset ends)
    {
        foreach (var chart in new[] { _napalm, _conflict }) await fixture.Seed.SeedWeeklyChartAsync(chart, ends);
        await fixture.Seed.SeedDailyStepAsync(_conflict, DateTimeOffset.UtcNow.AddHours(5));
    }

    private async Task KnowSomebodyAsync()
    {
        await fixture.Seed.SeedRivalAsync(_player, _others[1]);
        await fixture.Seed.SeedPrivateCommunityAsync("Example Crew", [_player, _others[1], _others[2]]);
        await fixture.Seed.SeedPlaceAsync("Brazil", [_player, _others[6]]);
        await fixture.Seed.SeedWorldAsync([_player, .. _others]);
        await fixture.Seed.SeedHomeAsync("Brazil", null, _player, _others[0], _others[4]);
    }
}
