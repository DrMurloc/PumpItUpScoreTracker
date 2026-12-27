using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class TimeTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string Seoul = "Asia/Seoul";
    private const string SanFrancisco = "America/Los_Angeles";

    private IPage _page = null!;

    public static TheoryData<Engine> Engines => new(Enum.GetValues<Engine>());

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _page.CloseAsync();

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [MemberData(nameof(Engines))]
    public async Task OneMomentIsTheNextDayInSeoulAndStillTheOneBeforeInSanFrancisco(Engine engine)
    {
        await OpenAsync(engine, Seoul, "2026-12-10T12:00:00Z");
        await SaysAsync(("ko-late", "10월 21일"), ("ko-exact", "2026년 10월 21일 오전 8:30"), ("ko-clock", "오전 8:30"), ("ko-updated", "Updated 10월 21일"));

        await OpenAsync(engine, SanFrancisco, "2026-12-10T12:00:00Z");
        await SaysAsync(("en-late", "20 Oct"), ("en-exact", "20 Oct 2026, 4:30 pm"), ("en-clock", "4:30 pm"), ("en-updated", "Updated 20 Oct"));
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [MemberData(nameof(Engines))]
    public async Task ADayIsTheSameInBoth(Engine engine)
    {
        foreach (var zone in new[] { Seoul, SanFrancisco })
        {
            await OpenAsync(engine, zone, "2026-12-10T12:00:00Z");
            await SaysAsync(("en-season", "1 Oct"), ("ko-season", "10월 1일"), ("en-range", "28 Dec 2026 to 3 Jan 2027"));
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [MemberData(nameof(Engines))]
    public async Task AroundMidnightTheReadersOwnCalendarCounts(Engine engine)
    {
        await OpenAsync(engine, Seoul, "2026-10-20T15:10:00Z");
        await SaysAsync(("en-midnight", "20 min ago"));
        await OpenAsync(engine, Seoul, "2026-10-21T15:10:00Z");
        await SaysAsync(("en-midnight", "2 days ago"));
        await OpenAsync(engine, Seoul, "2026-10-26T15:10:00Z");
        await SaysAsync(("en-midnight", "20 Oct"), ("ko-midnight", "10월 20일"));

        await OpenAsync(engine, SanFrancisco, "2026-10-21T15:10:00Z");
        await SaysAsync(("en-midnight", "yesterday"), ("ko-midnight", "어제"));
        await OpenAsync(engine, SanFrancisco, "2026-10-26T15:10:00Z");
        await SaysAsync(("en-midnight", "6 days ago"));
    }

    [Fact]
    [Trait("Verifies", "LIB-009")]
    public async Task ASentenceThatEndsWithAShortenedMonthHasOneFullStop()
    {
        await OpenAsync(Engine.Chrome, SanFrancisco, "2026-12-10T12:00:00Z");

        await SaysAsync(("fr-sentence", "It’s from 20 oct."), ("en-sentence", "It’s from 20 Oct."), ("ko-sentence", "It’s from 10월 20일."));
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [MemberData(nameof(Engines))]
    public async Task TheYearIsWrittenWhenItIsNotTheReadersOwn(Engine engine)
    {
        await OpenAsync(engine, Seoul, "2026-12-31T15:45:00Z");
        await SaysAsync(("en-new-year", "1 Jan"), ("en-holidays", "20 Dec 2026"), ("ko-holidays", "2026년 12월 20일"));
        await OpenAsync(engine, SanFrancisco, "2026-12-31T15:45:00Z");
        await SaysAsync(("en-new-year", "31 Dec"), ("en-holidays", "20 Dec"));

        await OpenAsync(engine, SanFrancisco, "2027-01-15T12:00:00Z");
        await SaysAsync(("en-new-year", "31 Dec 2026"));
        await OpenAsync(engine, Seoul, "2027-01-15T12:00:00Z");
        await SaysAsync(("en-new-year", "1 Jan"));
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [MemberData(nameof(Engines))]
    public async Task WhileThePageIsOpenItStaysTrue(Engine engine)
    {
        await OpenAsync(engine, SanFrancisco, "2026-10-20T23:30:10Z", ticks: true);
        await SaysAsync(("en-updated", "Updated just now"), ("en-closes", "2 days left"));

        foreach (var (minutes, ago) in new[] { (1, "1 min ago"), (58, "59 min ago"), (1, "1 h ago"), (60, "2 h ago"), (24 * 60, "yesterday"), (5 * 24 * 60, "6 days ago"), (24 * 60, "20 Oct") })
        {
            if (minutes > 1) await _page.Clock.FastForwardAsync((minutes - 1) * 60_000);
            await _page.Clock.RunForAsync(60_000);
            await SaysAsync(("en-updated", $"Updated {ago}"));
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [MemberData(nameof(Engines))]
    public async Task OnABoardTheDaysAreItsOwnWhereverItsReaderIs(Engine engine)
    {
        foreach (var (zone, exact) in new[] { (Seoul, "26 Nov 2026, 12:00 pm"), (SanFrancisco, "25 Nov 2026, 7:00 pm") })
        {
            await OpenAsync(engine, zone, "2026-11-26T20:00:00Z");
            await SaysAsync(("en-monday", "Monday"), ("ko-monday", "월요일"), ("pt-BR-monday", "segunda"));
            await SaysAtItsEndAsync("en-night", "yesterday");
            await SaysAtItsEndAsync("en-morning", "today");
            Assert.Equal(exact, (await _page.Locator("#en-night").GetAttributeAsync("title"))!.Replace('\u00a0', ' ').Replace('\u202f', ' '));
        }

        await OpenAsync(engine, Seoul, "2026-12-01T05:10:00Z");
        await SaysAsync(("en-monday", "24 Nov"), ("en-night", "Wednesday"));
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [MemberData(nameof(Engines))]
    public async Task OnABoardAMomentGoesFromMinutesToHoursToItsDayWhileThePageIsOpen(Engine engine)
    {
        await OpenAsync(engine, SanFrancisco, "2026-11-26T05:00:10Z", ticks: true);
        await SaysAsync(("en-morning", "now"), ("en-night", "2 h ago"));

        foreach (var (minutes, ago) in new[] { (17, "17 min ago"), (43, "1 h ago"), (11 * 60 - 1, "11 h ago"), (1, "today"), (12 * 60, "yesterday"), (24 * 60, "Thursday") })
        {
            if (minutes > 1) await _page.Clock.FastForwardAsync((minutes - 1) * 60_000);
            await _page.Clock.RunForAsync(60_000);
            await SaysAtItsEndAsync("en-morning", ago);
        }
    }

    [Theory]
    [MemberData(nameof(Engines))]
    public async Task ACountdownTicksInItsLastTwoHoursAndSaysWhenItIsOver(Engine engine)
    {
        foreach (var (left, says, state) in new[]
                 {
                     (TimeSpan.FromDays(3), "3 days left", null), (TimeSpan.FromHours(47.5), "47 h left", null), (TimeSpan.FromHours(2.01), "2 h left", null),
                     (new TimeSpan(1, 59, 59), "1:59:59 left", "ticks"), (new TimeSpan(0, 59, 9), "59:09 left", "soon"), (TimeSpan.Zero, "Closed", "over")
                 })
        {
            await OpenAsync(engine, Seoul, $"{Times.Closes - left:O}");
            await SaysAsync(("en-closes", says));
            Assert.Equal(state, await _page.Locator("#en-closes").GetAttributeAsync("data-state"));
        }

        foreach (var (left, says) in new[]
                 {
                     (TimeSpan.FromSeconds(3), new[] { "0:03 left", "0:02 left", "0:01 left", "Closed" }), (new TimeSpan(2, 0, 1), ["2 h left", "2:00:00 left", "1:59:59 left"]),
                     (new TimeSpan(2, 0, 0, 1), ["2 days left", "48 h left"])
                 })
        {
            await OpenAsync(engine, Seoul, $"{Times.Closes - left:O}", ticks: true);
            foreach (var words in says)
            {
                await SaysAsync(("en-closes", words));
                await _page.Clock.RunForAsync(1_000);
            }
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-009")]
    [InlineData(Seoul)]
    [InlineData(SanFrancisco)]
    public async Task WithoutAScriptTheDayIsRightInBothBecauseItSaysWhoseItIs(string zone)
    {
        _page = await storybook.BlankAsync(Engine.Chrome, new BrowserNewPageOptions { TimezoneId = zone, JavaScriptEnabled = false }, _ => { });
        await _page.GotoAsync("/Lab/Times");

        await SaysAsync(("en-late", "20 Oct 2026 UTC"), ("en-exact", "20 Oct 2026 UTC"), ("en-updated", "Updated 20 Oct 2026 UTC"), ("en-season", "1 Oct 2026"));
        await Expect(_page.Locator("#en-late")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("en-US", "4:30 pm")]
    [InlineData("en-GB", "16:30")]
    public async Task AReaderOfEnglishGetsTheClockTheirOwnComputerShows(string computer, string clock)
    {
        await OpenAsync(Engine.Chrome, SanFrancisco, "2026-12-10T12:00:00Z", computer: computer);

        await SaysAsync(("en-clock", clock), ("ko-clock", "오후 4:30"));
    }

    private async Task OpenAsync(Engine engine, string zone, string now, bool ticks = false, string computer = "en-US")
    {
        var moment = DateTimeOffset.Parse(now).UtcDateTime;
        if (_page != null!) await _page.CloseAsync();
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { TimezoneId = zone, Locale = computer }, _ => { });
        if (ticks) await _page.Clock.InstallAsync(new ClockInstallOptions { TimeDate = moment.AddMinutes(-10) }); else await _page.Clock.SetFixedTimeAsync(moment);
        await _page.GotoAsync("/Lab/Times");
        if (ticks) await _page.Clock.PauseAtAsync(moment);
    }

    private Task SaysAtItsEndAsync(string id, string words) => Expect(_page.Locator($"#{id}")).ToHaveTextAsync(new Regex($"(^|: ){words.Replace(' ', '\u00a0')}$", RegexOptions.None, TimeSpan.FromSeconds(1)));

    private async Task SaysAsync(params (string Id, string Words)[] times)
    {
        foreach (var (id, words) in times) await Expect(_page.Locator($"#{id}")).ToHaveTextAsync(words);
    }
}
