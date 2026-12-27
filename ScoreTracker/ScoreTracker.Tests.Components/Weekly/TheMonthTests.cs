using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.Web.Services;
using ScoreTracker.WeeklyChallenge.Contracts;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

public sealed class TheMonthTests : ComponentTestBase
{
    private static readonly User Me = WeekOf.Player("PlayerSix", country: "Brazil");
    private static readonly User First = WeekOf.Player("PlayerOne");
    private static readonly User Rival = WeekOf.Player("RivalOne");
    private static readonly User Clubmate = WeekOf.Player("CrewOne");
    private static readonly User Hidden = WeekOf.Player("HiddenOne", isPublic: false, country: "Brazil");

    private static readonly Chart S21 = WeekOf.Chart(ChartType.Single, 21, "Hi Bi");
    private static readonly Chart[] Charts = [S21, .. Enumerable.Range(10, 11).Select(level => WeekOf.Chart(level % 2 == 0 ? ChartType.Single : ChartType.Double, level, $"Song {level}")), WeekOf.Chart(ChartType.CoOp, 3, "Bee")];

    public TheMonthTests()
    {
        SetRendererInfo(new RendererInfo("Static", false));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(MixEnum.Phoenix2, "Combined, Singles, Doubles, Recap: Co-op")]
    [InlineData(MixEnum.Phoenix, "Combined, Singles, Doubles, Recap: Co-op")]
    [InlineData(MixEnum.Rise, "Combined, Singles, Weekly Charts: H. Doubles")]
    [InlineData(MixEnum.RiseArcade, "Combined, Singles, Doubles")]
    public void EachMixHasItsBoardsInTheBarAndBesideTheBoardAndTheAddressNamesOneOfThem(MixEnum mix, string boards)
    {
        var week = Week(Month(mix: mix, combined: [Standing(1, First)]));

        var page = Open(week, "month", mix: mix);

        foreach (var deck in new[] { ".wk-bar .piu-monthdeck", ".wk-side .piu-monthdeck[data-size=large]" }) Assert.Equal(boards, string.Join(", ", page.Find(deck).QuerySelectorAll(".key > b").Select(Words)));
        Assert.Equal(boards, string.Join(", ", page.FindAll(".wk-month [data-board] h2").Select(Words)));
        var doubles = mix == MixEnum.Rise ? "Weekly Charts: H. Doubles" : "Doubles";
        foreach (var (type, opens) in new[] { (null, "Combined"), ("Single", "Singles"), ("Double", doubles), ("double", doubles), ("CoOp", mix.HasOfficialSite() ? "Recap: Co-op" : "Combined"), ("HalfDouble", "Combined"), ("5", "Combined") })
        {
            var opened = Open(week, "month", type, mix: mix);
            Assert.Equal((type, opens), (type, Words(Assert.Single(Shown(opened.Find(".wk-month"), "h2")))));
            Assert.All(opened.FindAll("[data-deck=month] [aria-selected=true] > b"), key => Assert.Equal(opens, Words(key)));
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    public void WhereTheAddressNamesTheMonthItsBoardIsInTheResponseAndOtherwiseItWaitsAndTheWeekIsThere()
    {
        var week = Week(Month(combined: [Standing(1, First), Standing(2, Me, S21)]));

        var (month, other) = (Open(week, "Month", "Double"), Open(week, null, "Double"));

        Assert.Equal([".wk-bar .piu-monthdeck", ".wk-month", ".wk-side .piu-monthdeck"], OnThePage(month));
        Assert.Equal([".wk-bar .piu-deck", ".wk-boards", ".wk-side .piu-deck"], OnThePage(other));
        Assert.Empty(month.FindAll("[data-pane=month] > template"));
        Assert.Equal(2, other.FindAll("[data-pane=month] > template").Count);
        Assert.Empty(other.FindAll("[data-board]"));
        Assert.Contains("PlayerOne", ((IHtmlTemplateElement)other.Find(".wk-month > template")).Content.TextContent);
        Assert.Equal("/WeeklyCharts?tab=month&type=Double", other.FindAll(".wk-line .piu-tabs > a")[1].GetAttribute("href"));
        Assert.Empty(Open(new WeekView([]), "month").FindAll("[data-pane], .piu-monthdeck"));

        static string[] OnThePage(IRenderedFragment page) => new[] { ".wk-bar .piu-deck", ".wk-bar .piu-monthdeck", ".wk-boards", ".wk-month", ".wk-latest", ".wk-side .piu-deck", ".wk-side .piu-monthdeck" }.Where(part => page.FindAll(part).Any(IsShown)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    public void AKeySaysYourPlaceAndWhoLeadsAndADashWhereYouAreNot()
    {
        var month = Month(combined: [Standing(1, First), Standing(2, Me, S21)], singles: [Standing(1, Me, S21)], doubles: [Standing(1, First)]);

        Assert.Equal(["You#2 of 2|1PlayerOne", "You#1 of 1|1PlayerSix", "–|1PlayerOne", "–|Weekly Charts: Nobody yet"], Keys(Open(Week(month), "month")));
        Assert.Equal(["|1PlayerOne", "|1PlayerSix", "|1PlayerOne", "|Weekly Charts: Nobody yet"], Keys(Open(Week(month), "month", isSignedIn: false)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(1, true, "Your 1 entry counts for 347 PUMBILITY. Room for 11 more")]
    [InlineData(5, true, "Your 5 entries count for 1,723 PUMBILITY. Room for 7 more")]
    [InlineData(12, true, "Your 12 entries count for 4,092 PUMBILITY. Better ones take their place")]
    [InlineData(5, false, "Your 5 entries count for 1,723 PUMBILITY.")]
    public void TheHeadSaysWhichWeekItIsYourPlaceAndWhatYoursCountForWithThePicturesOfUpToEight(int entries, bool isRunning, string says)
    {
        var counted = Charts.Take(entries).Select((chart, at) => (chart, 990_000 - at * 1_000, 346.51 - at)).ToArray();

        var board = Board(Open(Week(Month(3, isRunning, combined: [Standing(1, First), WeekOf.Standing(2, Me, 19.65, counted)])), "month"));

        Assert.Equal(("Week 3 of the month · best 12 count", "#2of 2", says), (Words(board.QuerySelector(".piu-eyebrow")!), Words(board.QuerySelector(".lead")!), Words(board.QuerySelector(".story")!)));
        Assert.Equal(2, board.QuerySelectorAll(".story b").Length);
        Assert.Equal(Math.Min(entries, 8), board.QuerySelectorAll(".art[data-many] img").Length);
        Assert.Equal(isRunning, board.QuerySelector("[data-mark=you] .under:not(.brief)") != null);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    public void WithoutAnEntryItSaysWhoLeadsAndCoOpHasScoresInPlaceOfPumbility()
    {
        var month = Month(combined: [Standing(1, First, S21)], coOp: [WeekOf.Standing(1, Rival, 0, (Charts[^1], 986_755, 986_755)), WeekOf.Standing(2, null, 0, (Charts[^1], 900_000, 900_000))]);

        foreach (var isSignedIn in new[] { true, false })
        {
            var (combined, coOp) = (Board(Open(Week(month), "month", isSignedIn: isSignedIn)), Board(Open(Week(month), "month", "CoOp", isSignedIn)));
            Assert.Equal(("PlayerOne leads with 330 PUMBILITY", "RivalOne leads with 986,755"), (Words(combined.QuerySelector(".story")!), Words(coOp.QuerySelector(".story")!)));
            Assert.Null(combined.QuerySelector(".lead"));
            Assert.Equal((1, "Score 986,755", "no", 0), (combined.QuerySelectorAll(".art[data-many] img").Length, Words(coOp.QuerySelector(".row > .cell:not([data-quiet])")!), coOp.QuerySelector(".piu-player b[translate], .story b")!.GetAttribute("translate"), coOp.QuerySelectorAll(".brief").Length));
            Assert.Contains("Someone who left", coOp.TextContent);
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(34, "Weekly Charts: 13 more", 22)]
    [InlineData(22, "Weekly Charts: 1 more", 22)]
    [InlineData(21, null, 21)]
    [InlineData(20, null, 20)]
    [InlineData(1, null, 20)]
    public void ItShowsTheFirstTwentyThenHowManyAreBetweenAndYouAndTheRestWaitForAPress(int yours, string? between, int lines)
    {
        var rows = Enumerable.Range(1, 178).Select(place => WeekOf.Standing(place, place == yours ? Me : WeekOf.Player($"Player{place}"), 20 + place * .01, (S21, 900_000, 5_000 - place * 1.4))).ToArray();

        var board = Board(Open(Week(Month(4, combined: rows)), "month"));

        var shown = Shown(board, ".piu-board > li").ToArray();
        Assert.Equal(lines, shown.Length);
        Assert.Equal(Enumerable.Range(1, 20).Select(place => $"{place}"), shown.Take(20).Select(row => Words(row.QuerySelector(".place")!)));
        Assert.Equal(between, shown.Where(row => row.ClassList.Contains("gap")).Select(Words).SingleOrDefault());
        Assert.Equal(yours == 1 ? $"{yours}" : $"{yours}|2 to #{yours - 1}", string.Join('|', Shown(shown.Single(row => row.GetAttribute("data-mark") == "you"), ".place, .under:not(.brief)").Select(Words)));
        Assert.Equal((178 - (yours > 20 ? 21 : 20), "Weekly Charts: Show all 178"), (((IHtmlTemplateElement)board.QuerySelector(".piu-boardbox > template")!).Content.QuerySelectorAll(".row").Length, Words(Assert.Single(Shown(board, "[data-rows]")))));
        Assert.Equal(("Level 20.01", "PUMBILITY 4,999", "20.01 lvl"), (Words(shown[0].QuerySelector(".cell[data-quiet]")!), Words(shown[0].QuerySelector(".cell:not([data-quiet])")!), Words(shown[0].QuerySelector(".brief")!)));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    public void TwentyPlayersNeedNoButtonAndABoardWithoutAnybodySaysSo()
    {
        var month = Month(combined: Enumerable.Range(1, 20).Select(place => Standing(place, WeekOf.Player($"Player{place}"))).ToArray());

        Assert.Empty(Board(Open(Week(month), "month")).QuerySelectorAll("[data-rows], template"));
        var nobody = Board(Open(Week(month), "month", "Single"));
        Assert.Equal(("Weekly Charts: Nobody yet", 0), (Words(nobody.QuerySelector(".piu-openplace b")!), nobody.QuerySelectorAll(".piu-board, .story, .lead, .art, .light").Length));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    [Trait("Verifies", "WEEKPAGE-012")]
    public void WithAGroupPickedNobodyFromOutsideItIsNamedAnywhereInTheMonth()
    {
        var others = Enumerable.Range(1, 25).Select(at => WeekOf.Player($"OutsideOne{at}")).ToArray();
        User[] ranked = [First, .. others, Rival, Me, Hidden, Clubmate];
        MonthRow[] all = [.. ranked.Select((player, at) => WeekOf.Standing(at + 1, player, 20, (Charts[at % 12], 900_000, 3_000 - at * 10)))], withoutMe = [.. all.Where(row => row.Player != Me).Select((row, at) => row with { Place = at + 1 })];
        var week = WeekOf.InGroups(Week(Month(combined: all, singles: withoutMe, doubles: [all[0]])), Me, (WeekCrowd.Rivals, null, [Rival]), (WeekCrowd.Community, "Example Crew", [Clubmate, Rival]));

        var page = Open(week, "month", crowd: "rivals");

        var (combined, singles) = (Board(page), page.Find(".wk-month [data-board=Single]"));
        Assert.Equal(["1 RivalOne", "2 PlayerSix"], Shown(combined, ".row").Select(row => $"{Words(Shown(row, ".place").Single())} {Words(row.QuerySelector(".piu-player > .name")!)}"));
        Assert.Equal(("#2 of 2", "11 to #1", 0), (Joined(Shown(combined, ".lead > *")), Words(Shown(combined, "[data-mark=you] .under:not(.brief)").Single()), Shown(combined, "[data-rows], .gap").Count()));
        Assert.Equal("RivalOne leads with 2,740 PUMBILITY", Joined(NotHidden(singles, ".story > *")));
        Assert.Equal([Charts[2].Song.ImagePath.ToString()], NotHidden(singles, ".art[data-many]").Select(art => art.QuerySelector("img")!.GetAttribute("src")));
        Assert.Equal(["You#2 of 2|1RivalOne", "–|1RivalOne", "–|Weekly Charts: Nobody yet", "–|Weekly Charts: Nobody yet"], Keys(page));
        Assert.Equal("Weekly Charts: Nobody yet", Words(NotHidden(page.Find(".wk-month [data-board=Double]"), ".piu-openplace b").Single()));
        foreach (var part in page.FindAll("[data-pane=month]")) Assert.DoesNotMatch("OutsideOne|PlayerOne|CrewOne|HiddenOne", string.Join(' ', NotHidden(part, "*").Where(each => each.ChildElementCount == 0 && each.NodeName != "TEMPLATE").Select(each => each.TextContent)));
        Assert.Equal("#28 of 30", Joined(Shown(Board(Open(week, "month")), ".lead > *")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-013")]
    [Trait("Verifies", "WEEKPAGE-020")]
    public void TheKeyNamesTheSignsOnTheRowsThatShowAndAPrivatePlayerIsOnlyAName()
    {
        MonthRow[] rows = [Standing(1, Rival), Standing(2, Hidden), .. Enumerable.Range(3, 20).Select(place => Standing(place, WeekOf.Player($"Player{place}"))), Standing(23, Clubmate)];
        var week = WeekOf.InGroups(Week(Month(combined: rows)), Me, (WeekCrowd.Rivals, null, [Rival]), (WeekCrowd.Community, "Example Crew", [Clubmate]));

        var page = Open(week, "month");
        var board = Board(page);

        Assert.Equal("Rival", Words(Shown(board, ".piu-marks").Single()));
        Assert.Contains(board.QuerySelectorAll(".piu-marks[hidden]"), key => key.GetAttribute("data-else")!.Split(' ').Contains("everyone") && Words(key) == "RivalIn your communities");
        var hidden = board.QuerySelectorAll(".row").Single(row => row.TextContent.Contains("HiddenOne", StringComparison.Ordinal));
        Assert.Equal((0, null, 0), (hidden.QuerySelectorAll("a").Length, hidden.GetAttribute("data-mark"), hidden.QuerySelectorAll(".piu-sign").Length));
        Assert.DoesNotContain(Hidden.Id.ToString(), page.Markup);
        Assert.DoesNotContain("#1234", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-021")]
    public void WhatCountsForYouListsYoursMostValuableFirstAndLeadsToTheirBoardOrToTheChart()
    {
        var (before, broken, coOp) = (Charts[1], Charts[2], Charts[^1]);
        var month = Month(3, combined: [Standing(1, First), WeekOf.Standing(2, Me, 20, (before, 993_940, 347.2), (S21, 981_240, 330.4), (broken, 800_000, 0))], coOp: [WeekOf.Standing(1, Me, 20, (coOp, 986_755, 986_755))]);

        var panel = Shown(Open(Week(month), "month").Find(".wk-side > [data-pane=month]"), ".piu-panel").Single();

        Assert.Equal(("What counts for you", "3 of 12"), (Words(panel.QuerySelector("h2")!), Words(panel.QuerySelector(".note")!)));
        Assert.Equal([$"{before.CanonicalPath()}|Song 10|993,940|347", "/WeeklyCharts?chart=s21|Hi Bi|981,240|330", $"{broken.CanonicalPath()}|Song 11|800,000|0"],
            panel.QuerySelectorAll(".wk-counts a").Select(entry => $"{entry.GetAttribute("href")}|{Words(entry.QuerySelector(".name")!)}|{Words(entry.QuerySelector(".piu-score > .n")!)}|{Words(entry.QuerySelector(".piu-value")!)}"));
        Assert.Empty(Shown(Open(Week(month), "month", "CoOp").Find(".wk-side > [data-pane=month]"), ".piu-value"));
        Assert.Empty(Shown(Open(Week(month), "month", "Single").Find(".wk-side > [data-pane=month]"), ".piu-panel"));
        Assert.Empty(Open(Week(month), "month", isSignedIn: false).FindAll(".wk-counts"));
        Assert.EndsWith("who=rivals&chart=s21", Open(WeekOf.InGroups(Week(month), Me, (WeekCrowd.Rivals, null, [First])), "month", crowd: "rivals").Find(".wk-counts a[href*=chart]").GetAttribute("href"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-020")]
    [InlineData(MixEnum.Phoenix, true)]
    [InlineData(MixEnum.Phoenix2, false)]
    [InlineData(MixEnum.Rise, false)]
    [InlineData(MixEnum.RiseArcade, false)]
    public void OnPhoenixAloneHowScoringWorksIsUnderIt(MixEnum mix, bool isThere)
    {
        var folds = Open(Week(Month(mix: mix)), "month", mix: mix).FindAll(".wk-month > .wk-how > details");

        Assert.Equal(isThere ? ["How Scoring Works"] : [], folds.Select(fold => Words(fold.QuerySelector("summary")!)));
        Assert.All(folds, fold => Assert.Contains("Ties break by total raw score.", fold.QuerySelector(".challenge-legend")!.TextContent));
    }

    [Fact]
    public void InJapaneseNoSpaceStandsBetweenTheTwoSentences()
    {
        var was = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ja-JP");
            Assert.Equal("Your 1 entry counts for 330 PUMBILITY.Room for 15 more", Words(Board(Open(Week(Month(combined: [Standing(1, Me, S21)])), "month")).QuerySelector(".story")!));
        }
        finally
        {
            CultureInfo.CurrentUICulture = was;
        }
    }

    private static MonthRow Standing(int place, User? player, Chart? chart = null) => WeekOf.Standing(place, player, 20, (chart ?? S21, 980_000, 330));

    private static MonthView Month(int weeks = 4, bool isRunning = true, MonthRow[]? combined = null, MonthRow[]? singles = null, MonthRow[]? doubles = null, MonthRow[]? coOp = null, MixEnum mix = MixEnum.Phoenix2) =>
        WeekOf.Month(weeks, Charts, combined, singles, doubles, coOp, isRunning, mix);

    private static WeekView Week(MonthView month) => WeekOf.Boards(new WeekBoard(S21, [WeekOf.Row(1, WeekOf.Player("OnTheWeek"), 990_000)])) with { Month = month };

    private static IElement Board(IRenderedFragment page) => Assert.Single(page.FindAll(".wk-month > [data-board]:not([hidden])"));

    private static string[] Keys(IRenderedFragment page) => page.FindAll(".wk-side .piu-monthdeck > .key").Select(key => $"{Words(Shown(key, ".mine").Single())}|{Words(Shown(key, ".led").Single())}").ToArray();

    private IRenderedComponent<WeekPage> Open(WeekView week, string? tab, string? type = null, bool isSignedIn = true, MixEnum mix = MixEnum.Phoenix2, string? crowd = null)
    {
        return RenderComponent<WeekPage>(page => page.Add(p => p.Week, week).Add(p => p.Mix, mix).Add(p => p.Theme, mix).Add(p => p.Now, WeekOf.Friday).Add(p => p.Reader, isSignedIn ? Me : null).Add(p => p.Tab, tab).Add(p => p.OfTheMonth, type).Add(p => p.Crowd, crowd));
    }

    private static string Joined(IEnumerable<IElement> parts) => string.Join(' ', parts.Select(Words));

    private static bool IsShown(IElement part) => part.Closest("[hidden]") == null;

    private static IEnumerable<IElement> Shown(IElement within, string what) => within.QuerySelectorAll(what).Where(IsShown);

    private static IEnumerable<IElement> NotHidden(IElement within, string what) => within.QuerySelectorAll(what).Where(part => part.Closest("[data-whose][hidden]") == null);

    private static string Words(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
