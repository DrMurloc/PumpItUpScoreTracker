using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class PlayerCardsTests : LeaderboardNumbersTestBase
{
    private static readonly Guid Them = Guid.NewGuid();

    private static readonly NumberFigures Played = new()
    {
        ArrowsPressed = 1_131_468, Steps = 604_212, TimePlayed = new TimeSpan(49, 12, 0), TimePerDay = TimeSpan.FromMinutes(41),
        Plays = 1_590, PlaysPerDay = 22.4, PlaysWithJudgments = 1_284, StageBreaks = 211, DaysPlayed = 71,
        MostTries = 41, MostTriesChartId = Paradoxx.Id
    };

    private readonly List<Chart> _opened = new();

    private static Chart Named(string song, int level, ChartType type = ChartType.Single)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix2, new Song(song, SongType.Arcade, new Uri("https://example.com/song.png"),
            TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), type, level, MixEnum.Phoenix2, null, 900);
    }

    private static PlayerPlace Place(LeaderboardKind board, int? place, int players, double figure, double? yours = null)
    {
        return new PlayerPlace(board, place, players, figure, yours);
    }

    private IRenderedComponent<PlayerNumbersCard> Card(MixEnum mix, NumberFigures figures, bool isYou = true,
        double? yours = null, params Chart[] charts)
    {
        var numbers = NumbersOn(mix).Select(n => n switch
        {
            LeaderboardKind.ArrowsPressed => Place(n, 25, 104, figures.ArrowsPressed, yours),
            LeaderboardKind.TimePlayed => Place(n, 15, 104, figures.TimePlayed.TotalSeconds, yours),
            LeaderboardKind.Plays => Place(n, figures.Plays == 0 ? null : 18, 104, figures.Plays, yours),
            LeaderboardKind.LongestStreak => Place(n, 36, 88, 9, yours),
            LeaderboardKind.PerfectGames => Place(n, null, 85, 0, yours),
            LeaderboardKind.MostTries => Place(n, 11, 104, figures.MostTries, yours),
            LeaderboardKind.Perfects => Place(n, 1_037, 1_204, 264, yours),
            _ => Place(n, 37, 104, 264, yours)
        }).ToArray();
        return RenderComponent<PlayerNumbersCard>(p => p
            .Add(c => c.InNumbers, new PlayerInNumbers(figures, numbers))
            .Add(c => c.Mix, mix)
            .Add(c => c.UserId, Them)
            .Add(c => c.IsYou, isYou)
            .Add(c => c.Charts, charts.Append(Paradoxx).ToDictionary(c => c.Id))
            .Add(c => c.OnOpenChart, EventCallback.Factory.Create<Chart>(this, _opened.Add)));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-015")]
    public void EachBoardIsATileWithThePlaceOutOfHowManyAndTheFigureAndOpensItsBoard()
    {
        var card = RenderComponent<PlayerBoardsCard>(p => p.Add(c => c.Boards, new[]
        {
            Place(LeaderboardKind.Pumbility, 40, 104, 17_828.4), Place(LeaderboardKind.CoOp, 3, 41, 37.52),
            Place(LeaderboardKind.DailyStep, 1_041, 3_101, 16_935)
        }));

        Assert.Equal(new[] { "PUMBILITY #40 of 104 · 17,828", "CO-OP #3 of 41 · 37.5%", "Daily Step #1041 of 3,101 · 16,935" },
            Texts(card.FindAll("a.cmp-tile")));
        Assert.Equal(new[] { "/Leaderboards/Rankings", "/Leaderboards/Rankings?b=coop", "/Leaderboards/Challenges?b=daily" },
            card.FindAll("a.cmp-tile").Select(t => t.GetAttribute("href")));
        Assert.Contains("--rarity-emerald", card.Find(".cmp-tile-num").GetAttribute("style"));
        Assert.Equal("All boards →", Text(card.Find("a[href='/Leaderboards']")));
    }

    [Theory]
    [Trait("Verifies", "PLAYER-016")]
    [InlineData(MixEnum.Phoenix2, "SSS+ Streak", "211 ended in a stage break")]
    [InlineData(MixEnum.Phoenix, "SSS+ Streak", "211 ended in a stage break")]
    [InlineData(MixEnum.Rise, "SSS Streak", "about 22 each day played")]
    [InlineData(MixEnum.RiseArcade, "SSS+ Streak", "about 22 each day played")]
    public void TheThreeLargestComeFirstThenTheMixsOtherNumbersButMostTries(MixEnum mix, string streak, string underPlays)
    {
        var card = Card(mix, Played);

        Assert.Equal(new[]
        {
            "Arrows Pressed 1,131,468+ #25 of 104 ≈ 604,000 of them steps, the rest hold ticks",
            "Time Played 49h 12m+ #15 of 104 about 41m each day played", $"Leaderboards: Plays 1,590+ #18 of 104 {underPlays}"
        }, card.FindAll(".lb-big .cmp-tile").Select(tile => string.Join(' ', Texts(tile.Children))));
        var smaller = Texts(card.FindAll(".lb-tiles .cmp-tile"));
        Assert.Equal(NumbersOn(mix).Count - 4, smaller.Length);
        Assert.Contains($"{streak} ≈ 9 #36 of 88", smaller);
        Assert.Contains("Perfect Games 0 Not on it yet", smaller);
        Assert.Contains("Perfects 264+ #1037 of 1,204", smaller);
        Assert.Contains("/Leaderboards/Numbers/Streak", card.FindAll(".lb-tiles a").Select(a => a.GetAttribute("href")));
        Assert.Equal("How it's counted →", Text(card.Find("a[href='/Leaderboards/HowItsCounted']")));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-016")]
    public void YourOwnFigureStandsUnderTheirsWithoutASign()
    {
        var card = Card(MixEnum.Phoenix2, Played, isYou: false, yours: 1_204);

        Assert.All(card.FindAll(".cmp-tile"), tile => Assert.Single(tile.QuerySelectorAll(".lb-tile-you")));
        Assert.Equal(new[] { "you 1,204", "you 20m", "you 1,204" }, Texts(card.FindAll(".lb-big .lb-tile-you")));
        Assert.Equal("1,590+", Text(card.FindAll(".lb-big .cmp-tile-num")[2]));
        Assert.Empty(Card(MixEnum.Phoenix2, Played).FindAll(".lb-tile-you"));
    }

    [Theory]
    [Trait("Verifies", "PLAYER-016")]
    [InlineData(0)]
    [InlineData(400)]
    public void WithNothingToEstimateFromArrowsHaveNoLineUnderThem(double steps)
    {
        var card = Card(MixEnum.Phoenix2, Played with { ArrowsPressed = 450, Steps = steps });

        Assert.Equal("Arrows Pressed 450+ #25 of 104", Text(card.Find(".lb-big .cmp-tile")));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-016")]
    [Trait("Verifies", "LANG-010")]
    public void TheBiggestDayIsWrittenAsThePagesLanguageWritesADate()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ja-JP");

            var card = Card(MixEnum.Phoenix2, Played with { BiggestDay = new DayFact(new DateOnly(2026, 10, 17), 43) });

            Assert.Equal("Biggest Day 2026年10月17日 Leaderboards: 43+ plays", Text(card.Find("a.lb-moment")));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-015")]
    [Trait("Verifies", "PLAYER-016")]
    [InlineData(MixEnum.Phoenix2, "Rarest Pass Full Moon 3 have passed it")]
    [InlineData(MixEnum.Rise, "Best chart placement Full Moon Leaderboards: #1003 of 1,007")]
    [InlineData(MixEnum.RiseArcade, "Pad and Keyboard Full Moon +29,333 over pad best")]
    public async Task TheFactsNameTheirChartsWhichOpenAndTheDayWhichOpensSessions(MixEnum mix, string itsOwn)
    {
        var cleaner = Named("Cleaner", 22);
        var fullMoon = Named("Full Moon", 21);
        var hiBi = Named("Hi Bi", 22, ChartType.Double);
        var figures = Played with
        {
            MostPlayedChart = new ChartFact(cleaner.Id, 38), ClosestCall = new GradeFact(hiBi.Id, 302, PhoenixLetterGrade.SSPlus),
            BiggestJump = new ChartFact(cleaner.Id, 84_210), BiggestDay = new DayFact(new DateOnly(2026, 10, 17), 43),
            RarestPass = mix == MixEnum.Phoenix2 ? new ChartFact(fullMoon.Id, 3) : null,
            BestChartPlacement = mix == MixEnum.Rise ? new PlacementFact(fullMoon.Id, 1_003, 1_007) : null,
            PadAndKeyboard = mix == MixEnum.RiseArcade ? new ChartFact(fullMoon.Id, 29_333) : null
        };

        var card = Card(mix, figures, charts: new[] { cleaner, fullMoon, hiBi });

        Assert.Equal(new[]
        {
            "Most Played Chart Cleaner Leaderboards: 38+ plays", "Most Tries · #11 Paradoxx 41+ before a pass", itsOwn,
            "Closest Call Hi Bi 302 short of SS+", "Biggest Jump Cleaner +84,210 in one play",
            "Biggest Day 17 October 2026 Leaderboards: 43+ plays"
        }, Texts(card.FindAll(".lb-moment")));
        Assert.Equal($"/Player/{Them}/Sessions", card.Find("a.lb-moment").GetAttribute("href"));

        for (var i = 0; i < 5; i++) await card.FindAll("button.lb-moment")[i].ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { cleaner, Paradoxx, fullMoon, hiBi, cleaner }, _opened);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void AFactWithNothingToNameHasNoRowAndAPassNobodyElseHasIsSaidOfOne()
    {
        var none = Card(MixEnum.Phoenix2, new NumberFigures { Plays = 1 });
        Assert.Empty(none.FindAll(".lb-moment"));

        var alone = Card(MixEnum.Phoenix2, new NumberFigures { Plays = 1, RarestPass = new ChartFact(Paradoxx.Id, 1) });
        Assert.Equal("Rarest Pass Paradoxx 1 has passed it", Text(alone.Find(".lb-moment")));
    }

    [Theory]
    [Trait("Verifies", "PLAYER-017")]
    [InlineData(MixEnum.Phoenix, "1,284 of your 1,590 plays came with judgments. Import at least every 50 plays so none are missed.")]
    [InlineData(MixEnum.Phoenix2, "1,284 of your 1,590 plays came with judgments. Import at least every 50 plays so none are missed.")]
    [InlineData(MixEnum.Rise, "Counted while the PIU Scores Watcher was open.")]
    [InlineData(MixEnum.RiseArcade, "Counted while the PIU Scores Watcher was open.")]
    public void YourOwnCardEndsWithWhatIsMissingAndSomebodyElsesDoesNot(MixEnum mix, string line)
    {
        Assert.Equal(line, Text(Card(mix, Played).Find(".lb-foot")));
        Assert.Empty(Card(mix, Played, isYou: false).FindAll(".lb-foot"));
    }

    [Theory]
    [Trait("Verifies", "PLAYER-017")]
    [InlineData(MixEnum.Phoenix, "Charts Passed", "Import your scores to start counting. Import Scores →", "/UploadPhoenixScores")]
    [InlineData(MixEnum.Phoenix2, "Charts Passed", "Import your scores to start counting. Import Scores →", "/UploadPhoenixScores")]
    [InlineData(MixEnum.Rise, "Full Combos", "The PIU Scores Watcher fills this in while you play. Community Tools →", "/CommunityTools")]
    [InlineData(MixEnum.RiseArcade, "Charts Passed", "The PIU Scores Watcher fills this in while you play. Community Tools →", "/CommunityTools")]
    public void WithNoPlayOnlyTheExactNumbersShowAndWhatFillsTheRest(MixEnum mix, string passes, string line, string href)
    {
        var card = Card(mix, new NumberFigures { RarestPass = new ChartFact(Paradoxx.Id, 3), MostTriesChartId = Paradoxx.Id });

        Assert.Equal(new[] { "Perfect Games 0 Not on it yet", $"{passes} 264 #37 of 104" }, Texts(card.FindAll(".cmp-tile")));
        Assert.Empty(card.FindAll(".lb-moment"));
        Assert.Equal(line, Text(card.Find(".lb-foot")));
        Assert.Equal(href, card.Find(".lb-foot a").GetAttribute("href"));
    }
}
