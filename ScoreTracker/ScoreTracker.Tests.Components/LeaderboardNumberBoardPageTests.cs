using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using Bunit.TestDoubles;
using Moq;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Pages.Leaderboards;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardNumberBoardPageTests : LeaderboardNumbersTestBase
{
    private const string Path = "/Leaderboards/Numbers";
    private const string LateImports = "At least this many. Plays beyond your last 50 are missed when you import late.";
    private const string OnlyJudged = "At least this many. Only plays that came with judgments can be counted.";
    private const string WatcherClosed = "At least this many. Plays made while the PIU Scores Watcher was closed are missed.";
    private const string FromBestScores = "Exact. It comes from best scores, so nothing is missing once they are imported.";

    private static readonly PlayerFigures Figures = new()
    {
        ChartsPassed = 1_412, CompetitiveLevel = 21.634,
        Numbers = new NumberFigures
        {
            Plays = 1_204, PerfectsShare = 94.76, TimePerDay = TimeSpan.FromSeconds(2_495.9), PlaysPerDay = 22.394,
            StreakLowestLevel = 17, StreakHighestLevel = 22, BadsPerPlay = 4.83, MissesPerPlay = 17.51, RoughGamesShare = 5.53,
            StageBreaksShare = 13.27, MostTriesChartId = Paradoxx.Id
        }
    };

    private GetLeaderboardQuery? _asked;

    private IRenderedComponent<NumberBoard> Open(string number, MixEnum mix = MixEnum.Phoenix2, string query = "",
        PlayerFigures? yours = null, LeaderboardFilter? filter = null, params LeaderboardRow[] rows)
    {
        GivenMix(mix);
        Mediator.Setup(m => m.Send(It.IsAny<GetLeaderboardQuery>(), It.IsAny<CancellationToken>()))
            .Callback<MediatR.IRequest<LeaderboardPage>, CancellationToken>((q, _) => _asked = (GetLeaderboardQuery)q)
            .ReturnsAsync(() => new LeaderboardPage(new LeaderboardsSummary(ReadAt, 104), new[] { LeaderboardKind.Pumbility },
                _asked!.Board is { } board && NumbersOn(mix).Contains(board) ? board : LeaderboardKind.Pumbility,
                filter ?? LeaderboardFilter.Everyone, rows, 104, 1, 3, null, null, Array.Empty<Name>(), new BoardsSoFar(24, 130))
            {
                Numbers = NumbersOn(mix), Yours = yours
            });
        Nav.NavigateTo($"{Path}/{number}{query}");
        return RenderComponent<NumberBoard>(p => p.Add(c => c.Number, number));
    }

    private static string[] Head(IRenderedComponent<NumberBoard> cut) => Texts(cut.Find(".olb-grid-head").Children);

    private static string[] Cells(IRenderedComponent<NumberBoard> cut) =>
        Texts(cut.Find(".olb-grid-row").Children.Skip(2).SkipLast(1));

    [Theory]
    [InlineData("Arrows", 1_131_468, new[] { "Leaderboards: Plays", "Leaderboards: Perfects share", "Arrows Pressed" }, new[] { "1,204+", "94.8%", "1,131,468+" })]
    [InlineData("Time", 177_120, new[] { "Leaderboards: Plays", "Per day played", "Time Played" }, new[] { "1,204+", "41m", "49h 12m+" })]
    [InlineData("Plays", 1_204, new[] { "Per day played", "Leaderboards: Plays" }, new[] { "22.4", "1,204+" })]
    [InlineData("Days", 71, new[] { "Leaderboards: Plays", "Days Played" }, new[] { "1,204+", "71+" })]
    [InlineData("Perfects", 1_020_584, new[] { "Leaderboards: Plays", "Of arrows", "Perfects" }, new[] { "1,204+", "94.8%", "1,020,584+" })]
    [InlineData("Streak", 15, new[] { "Leaderboards: Plays", "Levels", "Longest SSS+ Streak" }, new[] { "1,204+", "17–22", "≈ 15" })]
    [InlineData("PerfectGames", 46, new[] { "Leaderboards: Plays", "Leaderboards: Passed", "Perfect Games" }, new[] { "1,204+", "1,412", "46" })]
    [InlineData("Passed", 1_412, new[] { "Leaderboards: Plays", "Comp Lv", "Charts Passed" }, new[] { "1,204+", "21.63", "1,412" })]
    [InlineData("Bads", 6_204, new[] { "Leaderboards: Plays", "Per play", "Bads" }, new[] { "1,204+", "4.8", "6,204+" })]
    [InlineData("RoughGames", 88, new[] { "Leaderboards: Plays", "Of plays", "Rough Games" }, new[] { "1,204+", "5.5%", "88+" })]
    [InlineData("StageBreaks", 211, new[] { "Leaderboards: Plays", "Of plays", "Leaderboards: Stage Breaks" }, new[] { "1,204+", "13.3%", "211+" })]
    [InlineData("Tries", 41, new[] { "Chart", "Leaderboards: Plays", "Most Tries" }, new[] { "Paradoxx", "1,204+", "41+" })]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "NUMBERS-012")]
    public void EachBoardShowsThePlaysTheSecondFigureAndTheNumber(string number, double figure, string[] columns, string[] cells)
    {
        var cut = Open(number, rows: Row(1, "PlayerNineteen", figure, Figures));

        Assert.Equal(new[] { "#", "Player" }.Concat(columns).Append(""), Head(cut));
        Assert.Equal(cells, Cells(cut));
        Assert.Equal($"Phoenix 2 · {columns[^1]}", cut.Find(".sbd-eyebrow").TextContent);
        Assert.Empty(cut.FindAll(".olb-delta-up, .olb-delta-down"));
    }

    [Theory]
    [InlineData("Misses", 3_023, new[] { "Leaderboards: Plays", "Per play", "Misses" }, new[] { "1,204+", "17.5", "3,023+" })]
    [InlineData("FullCombos", 201, new[] { "Leaderboards: Plays", "Leaderboards: Passed", "Full Combos" }, new[] { "1,204+", "1,412", "201" })]
    [InlineData("Streak", 143, new[] { "Leaderboards: Plays", "Levels", "Longest SSS Streak" }, new[] { "1,204+", "17–22", "≈ 143" })]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "NUMBERS-012")]
    public void RisesOwnNumbersHaveTheirsToo(string number, double figure, string[] columns, string[] cells)
    {
        var cut = Open(number, MixEnum.Rise, rows: Row(1, "PlayerEleven", figure, Figures));

        Assert.Equal(new[] { "#", "Player" }.Concat(columns).Append(""), Head(cut));
        Assert.Equal(cells, Cells(cut));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public void AStreakOnOneLevelNamesItOnce()
    {
        var figures = new PlayerFigures { Numbers = new NumberFigures { StreakLowestLevel = 19, StreakHighestLevel = 19 } };

        Assert.Equal(new[] { "0+", "19", "≈ 3" }, Cells(Open("Streak", rows: Row(1, "PlayerEight", 3, figures))));
    }

    [Theory]
    [InlineData("Arrows", new[] { "olb-hide-narrow", "olb-hide-phone", "" })]
    [InlineData("Plays", new[] { "olb-hide-phone", "" })]
    [InlineData("Days", new[] { "olb-hide-narrow", "" })]
    [InlineData("Tries", new[] { "olb-hide-phone", "olb-hide-narrow", "" })]
    [Trait("Verifies", "NUMBERS-011")]
    public void ANarrowScreenLosesThePlaysAndAPhoneTheSecondFigureToo(string number, string[] hidden)
    {
        var cut = Open(number, rows: Row(1, "PlayerNineteen", 41, Figures));

        foreach (var row in new[] { ".olb-grid-head", ".olb-grid-row" })
            Assert.Equal(hidden, cut.Find(row).Children.Skip(2).SkipLast(1)
                .Select(c => c.ClassList.FirstOrDefault(name => name.StartsWith("olb-hide-")) ?? ""));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public void MostTriesNamesItsChartInAColumnAndUnderTheNameAndBothOpenIt()
    {
        var cut = Open("Tries", rows: new[] { Row(1, "PlayerSix", 41, Figures), Row(2, "PlayerSeven", 9) });

        var rows = cut.FindAll(".olb-grid-row");
        Assert.Equal(new[] { "lb-on", "lb-chart" }, rows[0].QuerySelectorAll("[data-open-chart]").Select(a => a.ClassName));
        Assert.All(rows[0].QuerySelectorAll("[data-open-chart]"), a =>
        {
            Assert.Equal(("Paradoxx", Paradoxx.Id.ToString()), (Text(a), a.GetAttribute("data-open-chart")));
            Assert.StartsWith("/Charts/", a.GetAttribute("href"));
            Assert.Equal("S26", a.QuerySelector("img")!.GetAttribute("alt"));
        });
        Assert.NotNull(rows[0].QuerySelector(".lb-who .lb-sub > .lb-on"));
        Assert.Contains("https://example.com/paradoxx.png", rows[0].QuerySelector(".lb-chart i")!.GetAttribute("style"));
        Assert.Empty(rows[1].QuerySelectorAll("[data-open-chart]"));
        cut.HasWhatItsScriptLooksFor("script[src*='js/open-rows.js']");
        Assert.StartsWith("--olb-grid-cols:66px minmax(150px,1.7fr) minmax(0,1.7fr) 1fr 1fr 4px;", cut.Find(".lb-rows").GetAttribute("style"));
        Assert.Equal(LeaderboardKind.MostTries, cut.FindComponent<Stub<LeaderboardOpenRows>>().Instance.Parameters.Get(r => r.Board));
        Assert.Empty(cut.FindAll("[data-open-row]"));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public void OnlyTheStreaksRowsOpen()
    {
        var row = Row(1, "PlayerEighteen", 15, Figures);

        Assert.Equal((row.Player.Id.ToString(), "Plays in the streak"), Open("Streak", rows: row).FindAll("[data-open-row]")
            .Select(b => (b.GetAttribute("data-open-row"), b.GetAttribute("aria-label"))).Single());
        foreach (var number in new[] { "Arrows", "Time", "Plays", "Days", "Perfects", "PerfectGames", "Passed", "Bads", "RoughGames" })
        {
            var cut = Open(number, rows: row);
            Assert.Empty(cut.FindAll("[data-open-row], [data-open-chart]"));
            Assert.Empty(cut.FindComponents<Stub<LeaderboardOpenRows>>());
        }
    }

    [Theory]
    [InlineData("Arrows", MixEnum.Phoenix2, OnlyJudged,
        "Every Perfect, Great, Good and Bad on plays that came with judgments. Hold ticks count, as they do in the game. Misses don't.")]
    [InlineData("Arrows", MixEnum.Rise, WatcherClosed,
        "Every Perfect, Great, Good and Bad on plays that came with judgments. Hold ticks count, as they do in the game. Misses don't.")]
    [InlineData("Time", MixEnum.Phoenix, LateImports, "The length of every song you played. A stage break counts up to where it ended.")]
    [InlineData("Plays", MixEnum.Phoenix2, LateImports, "Every play PIU Scores has seen, passed or not. Walk-offs aren't kept.")]
    [InlineData("Plays", MixEnum.RiseArcade, WatcherClosed, "Every play PIU Scores has seen, passed or not. Walk-offs aren't kept.")]
    [InlineData("Days", MixEnum.Phoenix2, LateImports, "Days with at least one play.")]
    [InlineData("Perfects", MixEnum.Phoenix, OnlyJudged, "Every Perfect on plays that came with judgments.")]
    [InlineData("Streak", MixEnum.Phoenix2,
        "About this many. A play that never reached PIU Scores could have ended the streak, or made it longer.",
        "The most plays in a row at SSS+, on charts from level 10 up. A lower grade or a stage break ends it, unless it was a Limbo Day's chart. Open a row to see the plays in it.")]
    [InlineData("Streak", MixEnum.Rise,
        "About this many. A play that never reached PIU Scores could have ended the streak, or made it longer.",
        "The most plays in a row at SSS, on charts from level 10 up. A lower grade or a stage break ends it, unless it was a Limbo Day's chart. Open a row to see the plays in it.")]
    [InlineData("PerfectGames", MixEnum.Phoenix2, FromBestScores, "Charts where your best score is 1,000,000.")]
    [InlineData("Passed", MixEnum.RiseArcade, FromBestScores, "Different charts you have passed.")]
    [InlineData("FullCombos", MixEnum.Rise, FromBestScores, "Charts where your best has the Full Combo or Perfect Game mark.")]
    [InlineData("Bads", MixEnum.Phoenix2, OnlyJudged, "Every Bad on plays that came with judgments.")]
    [InlineData("Misses", MixEnum.Rise, WatcherClosed, "Every Miss on plays that came with judgments.")]
    [InlineData("RoughGames", MixEnum.Phoenix, LateImports, "Passes with more than 20 Misses.")]
    [InlineData("StageBreaks", MixEnum.Phoenix2, LateImports, "Plays that ended before the song did.")]
    [InlineData("Tries", MixEnum.Phoenix2, LateImports, "The most plays it took you to pass one chart, and which chart.")]
    [InlineData("Tries", MixEnum.Rise, WatcherClosed, "The most plays it took you to pass one chart, and which chart.")]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "NUMBERS-012")]
    public void EachBoardSaysWhatItCountsAndHowSureItIs(string number, MixEnum mix, string sure, string counts)
    {
        var cut = Open(number, mix);

        Assert.Equal(counts, Text(cut.Find(".lb-say")));
        Assert.Equal($"{sure} How it's counted →", Text(cut.Find(".lb-sure")));
        Assert.Equal("/Leaderboards/HowItsCounted", cut.Find(".lb-sure a").GetAttribute("href"));
    }

    [Theory]
    [InlineData("Arrows", 1_590, 1_284, 269_649.4,
        "At least this many. 1,284 of your 1,590 plays came with judgments; the other 306 would add about 270,000.")]
    [InlineData("Perfects", 1_590, 1_284, 269_649.4, "At least this many. 1,284 of your 1,590 plays came with judgments.")]
    [InlineData("Bads", 1_590, 1_284, 269_649.4, "At least this many. 1,284 of your 1,590 plays came with judgments.")]
    [InlineData("Arrows", 5, 0, 0, "At least this many. 0 of your 5 plays came with judgments.")]
    [InlineData("Arrows", 1_590, 1_590, 0, OnlyJudged)]
    [InlineData("Arrows", 0, 0, 0, OnlyJudged)]
    [InlineData("Plays", 1_590, 1_284, 269_649.4, LateImports)]
    [Trait("Verifies", "NUMBERS-012")]
    public void YourOwnPlaysWithoutJudgmentsAreSaidOutLoud(string number, int plays, int judged, double wouldAdd, string expected)
    {
        SignIn();

        var cut = Open(number, yours: new PlayerFigures
        {
            Numbers = new NumberFigures
                { Plays = plays, PlaysWithJudgments = judged, PlaysWithoutJudgments = plays - judged, ArrowsWithoutJudgments = wouldAdd }
        });

        Assert.Equal($"{expected} How it's counted →", Text(cut.Find(".lb-sure")));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, new[]
    {
        "Arrows Pressed", "Time Played", "Leaderboards: Plays", "Days Played", "Perfects", "Longest SSS+ Streak", "Perfect Games", "Charts Passed", "Bads",
        "Rough Games", "Leaderboards: Stage Breaks", "Most Tries"
    })]
    [InlineData(MixEnum.Rise, new[]
    {
        "Arrows Pressed", "Time Played", "Leaderboards: Plays", "Days Played", "Perfects", "Longest SSS Streak", "Perfect Games", "Full Combos", "Bads",
        "Misses", "Most Tries"
    })]
    [Trait("Verifies", "NUMBERS-011")]
    public void ThePickerHoldsTheMixesNumbersAndKeepsTheCrowd(MixEnum mix, string[] expected)
    {
        SignIn();

        var cut = Open("Days", mix, "?who=rivals&find=neon&page=2", filter: new LeaderboardFilter(LeaderboardCrowd.Rivals));

        var options = cut.FindAll(".lb-pick option");
        Assert.Equal(expected, Texts(options));
        Assert.Equal(Path + "/Arrows?who=rivals", options[0].GetAttribute("value"));
        Assert.Equal((Path + "/Days?who=rivals", "Days Played"),
            options.Where(o => o.HasAttribute("selected")).Select(o => (o.GetAttribute("value")!, Text(o))).Single());
        Assert.Equal("const picked = this.value; this.value = this.querySelector('[selected]').value; location.href = picked;", cut.Find(".lb-pick").GetAttribute("onchange"));
        Assert.Equal(("← All numbers", Path), (Text(cut.Find(".lb-bar a.lb-link")), cut.Find(".lb-bar a.lb-link").GetAttribute("href")!));
        Assert.Equal(new GetLeaderboardQuery(mix, LeaderboardKind.DaysPlayed, new LeaderboardFilter(LeaderboardCrowd.Rivals), "neon", 2), _asked);
        Assert.Equal("By the Numbers", cut.Find(".olb-section-nav a[aria-current=page]").TextContent.Trim());
    }

    [Theory]
    [InlineData("Nothing", MixEnum.Phoenix2, Path)]
    [InlineData("RoughGames", MixEnum.Rise, Path)]
    [InlineData("Misses", MixEnum.Phoenix2, Path)]
    [InlineData("Arrows", MixEnum.XX, "/Leaderboards/Rankings")]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "BOARDS-001")]
    public void AnAddressTheMixHasNoNumberForGoesBackToAllOfThem(string number, MixEnum mix, string expected)
    {
        var cut = Open(number, mix);

        Assert.EndsWith(expected, Nav.Uri);
        Assert.Empty(cut.Markup.Trim());
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public void AnAddressInSmallLettersOpensTheSameBoard()
    {
        Assert.Equal("Phoenix 2 · Perfect Games", Open("perfectgames").Find(".sbd-eyebrow").TextContent);
    }
}
