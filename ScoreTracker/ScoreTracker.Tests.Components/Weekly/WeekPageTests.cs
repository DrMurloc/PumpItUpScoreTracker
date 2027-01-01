using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.WeeklyChallenge.Contracts;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

public sealed class WeekPageTests : ComponentTestBase
{
    private static readonly User Me = WeekOf.Player("PlayerSeven", country: "Brazil");

    public WeekPageTests()
    {
        SetRendererInfo(new RendererInfo("Static", false));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-001")]
    public void ABoardHasItsChartsPictureAndNameHowManyPlayersAndARowForEach()
    {
        var chart = WeekOf.Chart(ChartType.Single, 21, "Hi Bi");
        var rows = Enumerable.Range(1, 19).Select(place => WeekOf.Row(place, WeekOf.Player($"Player{place}"), 990_000 - place)).ToArray();

        var board = Open(WeekOf.Boards(new WeekBoard(chart, rows))).Find(".piu-openboard");

        Assert.Equal("Leaderboards: 19 players", Words(board.QuerySelector(".piu-eyebrow")!));
        Assert.StartsWith("Hi Bi", Words(board.QuerySelector("h2")!));
        Assert.Equal(chart.CanonicalPath(), board.QuerySelector("h2 > a")!.GetAttribute("href"));
        Assert.Equal("https://piu.test/art.png", board.QuerySelector(".stage img")!.GetAttribute("src"));
        Assert.Equal(Enumerable.Range(1, 19).Select(place => $"{place}"), board.QuerySelectorAll(".row > .place").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-001")]
    public void ARowSaysWhoWhenAndWithWhatAndAnImportHasItsCheck()
    {
        var imported = WeekOf.Player("PlayerOne", country: "Brazil");
        var rows = Rows(Open(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21),
        [
            WeekOf.Row(1, imported, 995_123, PhoenixPlate.UltimateGame, at: WeekOf.Friday),
            WeekOf.Row(2, WeekOf.Player("PlayerTwo"), 960_000, PhoenixPlate.FairGame, isBroken: true, isImported: false),
            WeekOf.Row(3, null, 940_000)
        ]))));

        Assert.Equal($"/Player/{imported.Id}", rows[0].QuerySelector("a.piu-player")!.GetAttribute("href"));
        Assert.Equal("https://piu.test/flag.png", rows[0].QuerySelector("img.flag")!.GetAttribute("src"));
        Assert.Equal("2026-11-27T12:00:00Z", rows[0].QuerySelector("time")!.GetAttribute("datetime"));
        Assert.Contains("995,123", Words(rows[0]));
        Assert.Contains("Ultimate Game", rows[0].InnerHtml);
        Assert.NotNull(rows[0].QuerySelector(".proof svg"));

        Assert.True(rows[1].QuerySelector(".piu-score")!.HasAttribute("data-broken"));
        Assert.Contains("Broken", rows[1].InnerHtml);
        Assert.DoesNotContain("Fair Game", rows[1].InnerHtml);
        Assert.Empty(rows[1].QuerySelectorAll("time, .proof svg"));

        Assert.Contains("Someone who left", Words(rows[2]));
        Assert.Null(rows[2].QuerySelector("a.piu-player"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-001")]
    public void APrivatePlayerIsListedAsTheyAreTodayAndNothingLeadsToThem()
    {
        var hidden = WeekOf.Player("PlayerTwo", isPublic: false);
        var week = WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [WeekOf.Row(1, hidden, 990_000), WeekOf.Row(2, WeekOf.Player("PlayerOne"), 980_000)]));

        var page = Open(week);

        Assert.Contains("PlayerTwo", Words(Rows(page)[0]));
        Assert.Null(Rows(page)[0].QuerySelector("a"));
        Assert.DoesNotContain(hidden.Id.ToString(), page.Markup);
        Assert.DoesNotContain("#1234", page.Markup);
        Assert.Contains($"/Player/{hidden.Id}", Open(week, hidden).Markup);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-006")]
    [InlineData(6, 4_848, null, "4,848", "4,848 to #6")]
    [InlineData(null, null, 32_858, "32,858", "First by 32,858")]
    public void YourRowSaysWhatTheNextPlaceTakesOrHowFarAheadYouAreAndSoDoesTheListOfAllCharts(int? next, int? points, int? firstBy, string bold, string whole)
    {
        var place = next + 1 ?? 1;
        var standing = new WeekStanding(place, next is { } above ? new NextPlace(above, points!.Value) : null, firstBy);
        var page = Open(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [WeekOf.Row(place, Me, 963_846)], standing)), Me);

        var yours = page.Find(".piu-openboard [data-mark=you]");
        Assert.Equal(whole, Words(yours.QuerySelector(".under:not(.brief)")!));
        Assert.Equal(bold, Words(yours.QuerySelector(".under b")!));
        Assert.Equal($"You #{place} · {whole}", Words(page.Find("#wk-all .key small")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-006")]
    public void SharingFirstPlaceSaysNothingOfALead()
    {
        var page = Open(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21),
            [WeekOf.Row(1, Me, 996_000), WeekOf.Row(1, WeekOf.Player("PlayerTwo"), 996_000)], new WeekStanding(1))), Me);

        Assert.Empty(page.FindAll(".piu-openboard [data-mark=you] .under:not(.brief)"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-006")]
    public void OnABoardYouAreNotOnYourRowWaitsAtItsFoot()
    {
        var week = WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [WeekOf.Row(1, WeekOf.Player("PlayerOne"), 990_000)]));

        var waiting = Open(week, Me).Find(".piu-openboard .row:last-child");
        Assert.Contains("pinned", waiting.ClassList);
        Assert.Contains("PlayerSeven", Words(waiting));
        Assert.Contains("You’re not on it yet", Words(waiting));
        Assert.Null(waiting.QuerySelector(".piu-score, time"));

        Assert.Empty(Open(week).FindAll(".pinned"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-007")]
    public void AChartNobodyHasPlayedIsAnOpenFirstPlaceWithRecordForWhoeverIsSignedIn()
    {
        var chart = WeekOf.Chart(ChartType.Single, 18);
        var week = WeekOf.Boards(new WeekBoard(chart, []));

        var mine = Open(week, Me);
        Assert.Contains("First place is open", Words(mine.Find(".piu-openplace")));
        var record = Assert.Single(mine.FindAll("[data-record]"));
        Assert.Equal((chart.Id.ToString(), "primary", "Record"), (record.GetAttribute("data-record"), record.GetAttribute("data-kind"), Words(record)));
        Assert.Empty(mine.FindAll(".piu-openboard .piu-board"));

        var visitors = Open(week);
        Assert.Contains("First place is open", Words(visitors.Find(".piu-openplace")));
        Assert.Empty(visitors.FindAll("[data-record]"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-011")]
    [InlineData(MixEnum.Phoenix, true)]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Rise, false)]
    [InlineData(MixEnum.RiseArcade, false)]
    public void AVisitorReadsWhatSigningInBringsAndAboutImportsOnlyWhereThereAreSome(MixEnum mix, bool imports)
    {
        var week = WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21, mix: mix), [WeekOf.Row(1, WeekOf.Player("PlayerOne"), 990_000)]));

        var line = Open(week, mix: mix).Find(".piu-openboard .wk-invite");

        Assert.Equal("Sign in, and your place shows on every board." + (imports ? " Your scores enter by themselves when you import them." : ""), Words(line.QuerySelector("p")!));
        Assert.Equal("/Login?returnUrl=%2FWeeklyCharts%3Fchart%3Ds21", line.QuerySelector("a")!.GetAttribute("href"));
        Assert.DoesNotContain("Sign in", Open(week, Me, mix).Find(".piu-openboard").TextContent);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, "Doubles", "d21", true)]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, "Weekly Charts: H. Doubles", "hd21", false, "hdb21")]
    [InlineData(MixEnum.RiseArcade, ChartType.Double, "Doubles", "d21", false)]
    public void EachMixHasItsOwnSidesAndCoOpOnlyWhereThereIsSome(MixEnum mix, ChartType doubles, string side, string id, bool hasCoOp, string bubble = "d21")
    {
        var boards = new List<WeekBoard> { new(WeekOf.Chart(ChartType.Single, 21, mix: mix), [], new WeekStanding(7)), new(WeekOf.Chart(doubles, 21, mix: mix), []) };
        if (hasCoOp) boards.Add(new WeekBoard(WeekOf.Chart(ChartType.CoOp, 3, mix: mix), []));

        var page = Open(WeekOf.Boards(boards.ToArray()), mix: mix);
        var ladder = page.Find(".wk-side .piu-deck");

        Assert.Equal(new[] { "Singles", side }, ladder.QuerySelectorAll(".side").Select(each => each.TextContent.Replace("Players", "").Trim()));
        Assert.Equal(hasCoOp ? ["s21", bubble, "coop3"] : ["s21", bubble], ladder.QuerySelectorAll(".key > img.piu-bubble").Select(each => Path.GetFileNameWithoutExtension(each.GetAttribute("src")!)));
        Assert.Equal(hasCoOp ? ["s21", id, "coop3"] : ["s21", id], ladder.QuerySelectorAll(".key").Select(key => key.GetAttribute("data-key")!));
        Assert.Contains("#7", Words(ladder.QuerySelector("[data-key=s21] .you")!));
        Assert.Equal("none", ladder.QuerySelector($"[data-key={id}]")!.GetAttribute("data-is"));
        Assert.Equal("0", Words(ladder.QuerySelector($"[data-key={id}] .n")!));
        foreach (var deck in new[] { ".wk-bar .piu-deck", ".wk-bar .piu-activity", "#wk-all .piu-deck", ".wk-boards .table" })
            Assert.Equal(boards.Count, page.FindAll($"{deck} [data-key]").Count);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData("d20", "d20")]
    [InlineData("COOP3", "coop3")]
    [InlineData("s25", "s21")]
    [InlineData("daily", "s21")]
    [InlineData("", "s21")]
    [InlineData(null, "s21")]
    public void TheAddressPicksTheBoardAndWhatTheWeekDoesNotHaveIsReadAsNothing(string? asked, string open)
    {
        var (s21, d20, coOp) = (WeekOf.Chart(ChartType.Single, 21), WeekOf.Chart(ChartType.Double, 20), WeekOf.Chart(ChartType.CoOp, 3));
        var week = new WeekView([new WeekBoard(d20, []), new WeekBoard(s21, []), new WeekBoard(coOp, [])], WeekOf.End, s21.Id);

        var page = Open(week, asked: asked);

        Assert.Equal(open, page.Find(".wk-boards .piu-swipeboards").GetAttribute("data-open"));
        Assert.Equal(open, page.Find(".wk-boards [data-pos=now]").GetAttribute("data-key"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    public void TwoChartsThatShareALevelSinceOneWasRatedAnewBothHaveAnAddress()
    {
        var (first, second) = (WeekOf.Chart(ChartType.Single, 21, "Hi Bi"), WeekOf.Chart(ChartType.Single, 21, "Napalm"));

        var page = Open(WeekOf.Boards(new WeekBoard(first, []), new WeekBoard(second, [])), asked: "s21-2");

        Assert.StartsWith("Napalm", Words(page.Find(".wk-boards [data-pos=now] h2")));
        Assert.Equal(new[] { "s21", "s21-2" }, page.FindAll(".wk-boards .lies").Select(board => board.GetAttribute("data-key")!));
    }

    [Theory]
    [InlineData(26 * 60 + 5, "Weekly Charts: Days Hours Left left")]
    [InlineData(3 * 60 + 15, "Weekly Charts: Hours Minutes Left left")]
    [InlineData(4, "Weekly Charts: Weekly Charts: 4m left")]
    [InlineData(0.4, "Weekly Charts: Weekly Charts: 1m left")]
    [InlineData(0, "")]
    public void TheHeadSaysHowMuchOfTheWeekIsLeft(double minutes, string left)
    {
        var page = Open(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [])), now: WeekOf.End.AddMinutes(-minutes));

        Assert.Equal("Weekly Charts", Words(page.Find("h1")));
        Assert.Equal("New charts Monday, midnight ET" + (left == "" ? "" : $" · {left}"), Words(page.Find(".wk-name > p")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-010")]
    public void BeforeTheWeeksChartsAreDrawnThePageSaysWhenTheyPost()
    {
        var page = Open(new WeekView([]) { FinishedWeeks = [new DateTimeOffset(2026, 11, 23, 5, 0, 0, TimeSpan.Zero)] }, Owner, isMaintainer: true);

        Assert.Equal("This week's charts post Monday at midnight ET.", Words(page.Find(".wk-none .piu-empty > b")));
        Assert.Empty(page.FindAll(".piu-openboard, .piu-deck, .wk-dock, #wk-all"));
        Assert.Equal("wk-unseen", page.Find(".wk-none button").GetAttribute("commandfor"));
        Assert.Equal("Process Weekly Charts", Words(page.Find("[data-rotate]")));
        Assert.Equal(new[] { "23 Nov", "16 Nov" }, page.FindAll(".wk-weeks option").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    [Trait("Verifies", "WEEKPAGE-009")]
    public void AFinishedWeekSaysSoAndHasNoTimesNoChecksNoRecordNoNextPlaceAndNoDailyStep()
    {
        var board = new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [WeekOf.Row(1, WeekOf.Player("PlayerOne"), 990_000, isImported: false), WeekOf.Row(2, Me, 980_000, isImported: false)], new WeekStanding(2));
        var other = new WeekBoard(WeekOf.Chart(ChartType.Double, 20), [WeekOf.Row(1, WeekOf.Player("PlayerOne"), 970_000, isImported: false)]);
        var week = Finished(board, other);

        var page = Open(week, Owner with { Id = Me.Id }, isMaintainer: true);

        Assert.Equal("Weekly Charts: Finished", Words(page.Find(".wk-name > p")));
        Assert.Equal(new[] { "s21", "d20" }, page.FindAll(".wk-boards .lies").Select(each => each.GetAttribute("data-key")!));
        Assert.Empty(page.FindAll(".piu-openboard time, .piu-openboard .proof, .piu-marks, [data-record], [data-rotate], .pinned, .under, .wk-steps, .wk-invite"));
        Assert.Equal("#2", Words(page.Find(".wk-side [data-key=s21] .you")).Replace("You ", ""));
        Assert.Equal("Leaderboards: Week of 16 Nov", Words(page.Find("#wk-all .piu-eyebrow")));
        Assert.Empty(Open(week).FindAll(".wk-invite"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    public void TheWeeksToPickStandByTheDayTheyBeganNewestFirstAndEachHasTheAddressPeopleKnow()
    {
        var week = Finished(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [WeekOf.Row(1, Me, 990_000)]));

        var picker = Open(week).Find(".wk-weeks");

        Assert.Equal(new[] { "23 Nov", "16 Nov", "9 Nov" }, picker.QuerySelectorAll("option").Select(Words));
        Assert.Equal("16 Nov", Words(Assert.Single(picker.QuerySelectorAll("option[data-on]"))));
        Assert.Equal("/WeeklyCharts /WeeklyCharts?week=2026-11-23 /WeeklyCharts?week=2026-11-16", picker.GetAttribute("data-weeks"));
        Assert.Equal("Week of", Words(picker.QuerySelector("label")!));
        Assert.Equal("23 Nov", Words(Open(week with { FinishedOn = null, EndsAt = WeekOf.End }).Find(".wk-weeks option[data-on]")));
    }

    [Theory]
    [InlineData("ko-KR", "11월 16일")]
    [InlineData("ja-JP", "11月16日")]
    [InlineData("fr-FR", "16 nov.")]
    public void ADayIsWrittenTheReadersWay(string culture, string day)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.Equal(day, Words(Open(Finished(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), []))).Find(".wk-weeks option[data-on]")));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-002")]
    [Trait("Verifies", "WEEKPAGE-008")]
    public void TheDailyStepIsTheLastKeyAndNoneOfTheWeeksCharts()
    {
        var (weekly, daily) = (new WeekBoard(WeekOf.Chart(ChartType.Single, 21), []), new WeekBoard(WeekOf.Chart(ChartType.Single, 17, "Horang Pungryuga"), [WeekOf.Row(1, Me, 941_500)], new WeekStanding(1)));

        var page = Open(WeekOf.Boards(weekly) with { Daily = WeekOf.Daily(daily) }, Me, asked: "DAILY");

        foreach (var deck in new[] { ".wk-bar .piu-deck", ".wk-bar .piu-activity", ".wk-side .piu-deck", "#wk-all .piu-deck", ".wk-boards .table" })
            Assert.Equal(new[] { "s21", "daily" }, page.FindAll($"{deck} [data-key]").Select(key => key.GetAttribute("data-key")!));
        Assert.Equal("Daily Step", Words(page.Find(".wk-side [data-key=daily] .name > span")));
        Assert.Equal("1 chart", Words(page.Find("#wk-all .piu-h2")));
        Assert.Equal("daily", page.Find(".wk-boards [data-pos=now]").GetAttribute("data-key"));
        Assert.Equal("s21", Open(WeekOf.Boards(weekly) with { Daily = WeekOf.Daily(daily) }, Me).Find(".wk-boards [data-pos=now]").GetAttribute("data-key"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-008")]
    [Trait("Verifies", "DAILY-017")]
    [InlineData(false, 1, 0, "Daily Step · Leaderboards: 1 player · Weekly Charts: Hours Minutes Left left")]
    [InlineData(true, 4, 0, "Limbo Day, lowest pass wins · Leaderboards: 4 players · Weekly Charts: Hours Minutes Left left")]
    [InlineData(false, 0, 149.5, "Daily Step · Weekly Charts: Nobody yet · Weekly Charts: Weekly Charts: 1m left")]
    [InlineData(false, 2, 150, "Daily Step · Leaderboards: 2 players")]
    public void ItsHeadSaysWhatItIsHowManyPlayersAndHowLongItIsOpen(bool isLimbo, int players, double minutesLater, string line)
    {
        var daily = new WeekBoard(WeekOf.Chart(ChartType.Single, 17), Enumerable.Range(1, players).Select(place => WeekOf.Row(place, WeekOf.Player($"Player{place}"), 900_000 + place)).ToArray());

        var page = Open(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [])) with { Daily = WeekOf.Daily(daily, isLimbo) }, asked: "daily", now: WeekOf.Friday.AddMinutes(minutesLater));

        Assert.Equal(line, Words(page.Find("[data-pos=now] .piu-openboard .piu-eyebrow")));
        Assert.Empty(page.FindAll("[data-pos=now] time"));
    }

    [Fact]
    [Trait("Verifies", "DAILY-007")]
    [Trait("Verifies", "WEEKPAGE-008")]
    public void RecordKnowsTheDailyStepFromTheSameChartsBoardOfTheWeek()
    {
        var chart = WeekOf.Chart(ChartType.Single, 21);
        var week = WeekOf.Boards(new WeekBoard(chart, [WeekOf.Row(1, Me, 990_000)])) with { Daily = WeekOf.Daily(new WeekBoard(chart, [])) };

        var records = Open(week, Me).FindAll("[data-record]");

        Assert.Equal(new[] { (chart.Id.ToString(), false), (chart.Id.ToString(), true) }, records.Select(record => (record.GetAttribute("data-record")!, record.HasAttribute("data-daily"))));
        Assert.Empty(Open(week).FindAll("[data-record]"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-008")]
    public void UnderItStandYourLastOnesEachOnALineAndNothingForSomebodyWhoHasNone()
    {
        DailyStepHistoryRecord On(int day, int place, int of, bool isBroken) => new(new DateTimeOffset(2026, 11, day, 5, 0, 7, TimeSpan.Zero), Guid.NewGuid(), false, place, of, 973_300, isBroken ? null : PhoenixPlate.MarvelousGame, isBroken);
        var weekly = new WeekBoard(WeekOf.Chart(ChartType.Single, 21), []);
        var daily = new WeekBoard(WeekOf.Chart(ChartType.Single, 17), [WeekOf.Row(1, WeekOf.Player("PlayerOne"), 941_500)]);
        var past = new[] { new PastStep(WeekOf.Chart(ChartType.Single, 19), On(24, 2, 3, false)), new PastStep(WeekOf.Chart(ChartType.Double, 18), On(17, 1, 1, true)) };

        var page = Open(WeekOf.Boards(weekly) with { Daily = WeekOf.Daily(daily, false, past) }, Me);

        var steps = Assert.Single(page.FindAll(".wk-steps"));
        Assert.Equal("Your last Daily Steps", Words(steps.QuerySelector("h3")!));
        var lines = steps.QuerySelectorAll("li").ToArray();
        Assert.Equal(new[] { "24 Nov", "17 Nov" }, lines.Select(line => Words(line.QuerySelector(".on")!)));
        Assert.Equal(new[] { "#2 of 3", "#1 of 1" }, lines.Select(line => $"{Words(line.QuerySelector(":scope > b")!)} {Words(line.QuerySelector(":scope > small")!)}"));
        Assert.All(lines, line => Assert.Contains("973,300", Words(line)));
        Assert.Contains("Marvelous Game", lines[0].InnerHtml);
        Assert.True(lines[1].QuerySelector(".piu-score")!.HasAttribute("data-broken"));
        Assert.Equal("daily", page.FindAll(".wk-boards .lies").Single(board => board.QuerySelector(".wk-steps") != null).GetAttribute("data-key"));

        Assert.Empty(Open(WeekOf.Boards(weekly) with { Daily = WeekOf.Daily(daily) }, Me).FindAll(".wk-steps"));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    public void TheLaddersFootAndAllChartsByNameLeadToTheChartsNotYetFeatured()
    {
        var page = Open(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [])));

        foreach (var foot in new[] { ".wk-side .foot button", "#wk-all .foot button" })
        {
            var opens = page.Find(foot);
            Assert.Equal(("Weekly Charts: Charts not yet featured", "wk-unseen", "wk-unseen"), (Words(opens), opens.GetAttribute("commandfor"), opens.GetAttribute("data-asks")));
        }

        Assert.Equal("wk-unseen", page.Find("dialog#wk-unseen [data-slot]").GetAttribute("data-slot"));
        Assert.Empty(page.FindAll("dialog#wk-unseen .piu-chartrow a"));
    }

    [Fact]
    public void OnlyTheMaintainerFindsProcessWeeklyChartsAndTheListIsNamedByTheNumberOfCharts()
    {
        var week = WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), []), new WeekBoard(WeekOf.Chart(ChartType.Double, 21), []));

        Assert.Single(Open(week, Owner, isMaintainer: true).FindAll("[data-rotate]"));
        var page = Open(week, Me);
        Assert.Empty(page.FindAll("[data-rotate]"));
        Assert.Equal("2 charts", Words(page.Find("#wk-all .piu-h2")));
        Assert.Equal("New charts Monday, midnight ET", Words(page.Find("#wk-all .piu-eyebrow")));
        Assert.Equal("wk-all", page.Find(".wk-pull").GetAttribute("commandfor"));
    }

    private static WeekView Finished(params WeekBoard[] boards) => new(boards, OpensOn: boards[0].Chart.Id)
    {
        FinishedWeeks = [WeekOf.End.AddDays(-7), WeekOf.End.AddDays(-14)], FinishedOn = WeekOf.End.AddDays(-7)
    };

    private IRenderedComponent<WeekPage> Open(WeekView week, User? reader = null, MixEnum mix = MixEnum.Phoenix2, string? asked = null, bool isMaintainer = false, DateTimeOffset? now = null)
    {
        return RenderComponent<WeekPage>(page => page.Add(p => p.Week, week).Add(p => p.Mix, mix).Add(p => p.Theme, mix).Add(p => p.Now, now ?? WeekOf.Friday)
            .Add(p => p.Reader, reader).Add(p => p.Asked, asked).Add(p => p.IsMaintainer, isMaintainer)
            .Add(p => p.Flags, new Dictionary<Name, Uri> { ["Brazil"] = new("https://piu.test/flag.png") }));
    }

    private static IElement[] Rows(IRenderedFragment page) => page.FindAll(".piu-openboard .row").ToArray();

    private static string Words(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
