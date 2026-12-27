using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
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
        Assert.Equal($"/Chart/{chart.Id}", board.QuerySelector("h2 > a")!.GetAttribute("href"));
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
        Assert.Empty(Open(week, Me, mix).FindAll(".wk-invite"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(MixEnum.Phoenix2, ChartType.Double, "Doubles", "d21", true)]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble, "Weekly Charts: H. Doubles", "hd21", false)]
    [InlineData(MixEnum.RiseArcade, ChartType.Double, "Doubles", "d21", false)]
    public void EachMixHasItsOwnSidesAndCoOpOnlyWhereThereIsSome(MixEnum mix, ChartType doubles, string side, string id, bool hasCoOp)
    {
        var boards = new List<WeekBoard> { new(WeekOf.Chart(ChartType.Single, 21, mix: mix), [], new WeekStanding(7)), new(WeekOf.Chart(doubles, 21, mix: mix), []) };
        if (hasCoOp) boards.Add(new WeekBoard(WeekOf.Chart(ChartType.CoOp, 3, mix: mix), []));

        var page = Open(WeekOf.Boards(boards.ToArray()), mix: mix);
        var ladder = page.Find(".wk-side .piu-deck");

        Assert.Equal(new[] { "Singles", side }, ladder.QuerySelectorAll(".side").Select(each => each.TextContent.Replace("Players", "").Trim()));
        Assert.Equal(hasCoOp ? ["21", "Recap: Co-op"] : ["21"], ladder.QuerySelectorAll(".level").Select(Words));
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
        Assert.Equal("New charts Monday, midnight ET" + (left == "" ? "" : $" · {left}"), Words(page.Find(".wk-head > p")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-010")]
    public void BeforeTheWeeksChartsAreDrawnThePageSaysWhenTheyPost()
    {
        var page = Open(new WeekView([]), Owner, isMaintainer: true);

        Assert.Equal("This week's charts post Monday at midnight ET.", Words(page.Find(".wk-none")));
        Assert.Empty(page.FindAll(".piu-openboard, .piu-deck, .wk-dock, dialog"));
        Assert.Equal("Process Weekly Charts", Words(page.Find("[data-rotate]")));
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

    private IRenderedComponent<WeekPage> Open(WeekView week, User? reader = null, MixEnum mix = MixEnum.Phoenix2, string? asked = null, bool isMaintainer = false, DateTimeOffset? now = null)
    {
        return RenderComponent<WeekPage>(page => page.Add(p => p.Week, week).Add(p => p.Mix, mix).Add(p => p.Theme, mix).Add(p => p.Now, now ?? WeekOf.Friday)
            .Add(p => p.Reader, reader).Add(p => p.Asked, asked).Add(p => p.IsMaintainer, isMaintainer)
            .Add(p => p.Flags, new Dictionary<Name, Uri> { ["Brazil"] = new("https://piu.test/flag.png") }));
    }

    private static IElement[] Rows(IRenderedFragment page) => page.FindAll(".piu-openboard .row").ToArray();

    private static string Words(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
