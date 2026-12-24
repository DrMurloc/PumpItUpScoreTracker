using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Bunit;
using Moq;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Pages.Leaderboards;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardHowItsCountedPageTests : LeaderboardNumbersTestBase
{
    private const string EverythingIsIn = "Nothing, once your scores are in.";
    private const string TypedCountsToo = "Nothing. Scores you record yourself count too.";
    private const string BestScore = "Your best score on each chart, however it was recorded.";
    private const string Weekly = "Your best 4 charts each week, at their PUMBILITY.";
    private const string Daily = "Each day's chart, at its PUMBILITY. Limbo Days don't count.";
    private const string Imported = "Every play an import brought in, passed or not, Limbo Days included.";
    private const string Sent = "Every play the Watcher or another tool sent, Limbo Days included.";
    private const string Song = "Each song's length. A stage break counts up to where it ended.";
    private const string NoLength = "The same plays, and songs with no length on file.";
    private const string Judgments = "Judgments, added up. Hold ticks count, as they do in the game.";
    private const string Streak = "Plays in a row at SSS+, from level 10 up. A Limbo Day's chart never ends it.";
    private const string NeverArrived = "A play that never arrived could have ended it, or made it longer.";
    private const string StepFile = "Arrows Pressed without the hold ticks, from each chart's step file.";
    private const string LevelAverage = "Charts with no step file use the average for their level.";

    private static readonly LeaderboardKind[] OnEveryMix =
        { LeaderboardKind.Pumbility, LeaderboardKind.SinglesPumbility, LeaderboardKind.DoublesPumbility, LeaderboardKind.Completion };

    private IRenderedComponent<HowItsCounted> Open(MixEnum mix = MixEnum.Phoenix2, PlayerFigures? yours = null)
    {
        GivenMix(mix);
        var own = mix switch
        {
            MixEnum.Phoenix => new[] { LeaderboardKind.CoOp },
            MixEnum.Phoenix2 => new[]
                { LeaderboardKind.Hardmode, LeaderboardKind.SinglesHardmode, LeaderboardKind.DoublesHardmode, LeaderboardKind.CoOp },
            MixEnum.Rise => new[] { LeaderboardKind.ChartFirsts },
            _ => Array.Empty<LeaderboardKind>()
        };
        Mediator.Setup(m => m.Send(new GetLeaderboardQuery(mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LeaderboardPage(new LeaderboardsSummary(ReadAt, 104),
                OnEveryMix.Concat(own).Append(LeaderboardKind.WeeklyCharts).Append(LeaderboardKind.DailyStep).ToArray(),
                LeaderboardKind.Pumbility, LeaderboardFilter.Everyone, Array.Empty<LeaderboardRow>(), 104, 1, 3, null, null,
                Array.Empty<Name>(), new BoardsSoFar(24, 130)) { Numbers = NumbersOn(mix), Yours = yours });
        Nav.NavigateTo("/Leaderboards/HowItsCounted");
        return RenderComponent<HowItsCounted>();
    }

    private static PlayerFigures Yours(int plays, int judged, int fullImports = 0) => new()
    {
        Pumbility = 17_828.4,
        Numbers = new NumberFigures
        {
            ArrowsPressed = 1_131_468, Steps = 604_203.9, Plays = plays, PlaysWithJudgments = judged,
            PlaysWithoutJudgments = plays - judged, FullImports = fullImports
        }
    };

    public static TheoryData<MixEnum, string[][]> EveryMix()
    {
        string[] Row(params string[] row) => row;
        return new TheoryData<MixEnum, string[][]>
        {
            {
                MixEnum.Phoenix2, new[]
                {
                    Row("Exact"),
                    Row("PUMBILITY, Leaderboards: Completion, Hardmode, CO-OP", BestScore, "The start", EverythingIsIn),
                    Row("Charts Passed, Perfect Games", "Your best score on each chart.", "The start", EverythingIsIn),
                    Row("Weekly Charts", Weekly, "13 July 2026", TypedCountsToo),
                    Row("Daily Step", Daily, "13 July 2026", TypedCountsToo),
                    Row("Leaderboards: At least"),
                    Row("Leaderboards: Plays, Days Played, Most Tries, Leaderboards: Stage Breaks, Rough Games", Imported, "30 July 2026",
                        "Plays beyond your last 50 when you import, and walk-offs."),
                    Row("Time Played", Song, "30 July 2026", NoLength),
                    Row("Arrows Pressed, Perfects, Bads", Judgments, "17 July 2026", "Plays that came without judgments."),
                    Row("Leaderboards: About"),
                    Row("Longest SSS+ Streak", Streak, "30 July 2026", NeverArrived),
                    Row("Leaderboards: Steps", StepFile, "17 July 2026", LevelAverage)
                }
            },
            {
                MixEnum.Phoenix, new[]
                {
                    Row("Exact"),
                    Row("PUMBILITY, Leaderboards: Completion, CO-OP", BestScore, "The start", EverythingIsIn),
                    Row("Charts Passed, Perfect Games", "Your best score on each chart.", "The start", EverythingIsIn),
                    Row("Weekly Charts", Weekly, "June 2024", TypedCountsToo),
                    Row("Daily Step", Daily, "13 July 2026", TypedCountsToo),
                    Row("Leaderboards: At least"),
                    Row("Leaderboards: Plays, Days Played, Most Tries, Leaderboards: Stage Breaks, Rough Games", Imported, "30 July 2026",
                        "Plays beyond your last 50 when you import, walk-offs, and scores PIUGAME gives no date for."),
                    Row("Time Played", Song, "30 July 2026", NoLength),
                    Row("Arrows Pressed, Perfects, Bads", Judgments, "17 July 2026", "Plays that came without judgments."),
                    Row("Leaderboards: About"),
                    Row("Longest SSS+ Streak", Streak, "30 July 2026", NeverArrived),
                    Row("Leaderboards: Steps", StepFile, "17 July 2026", LevelAverage)
                }
            },
            {
                MixEnum.Rise, new[]
                {
                    Row("Exact"),
                    Row("PUMBILITY, Leaderboards: Completion, Chart #1s", BestScore, "The start", EverythingIsIn),
                    Row("Perfect Games, Full Combos", "Your best score on each chart.", "The start",
                        "A mark you never typed in, when the Watcher didn't see the play."),
                    Row("Weekly Charts", Weekly, "29 November 2026", TypedCountsToo),
                    Row("Daily Step", Daily, "29 November 2026", TypedCountsToo),
                    Row("Leaderboards: At least"),
                    Row("Leaderboards: Plays, Days Played, Most Tries", Sent, "You started", "Plays made while the Watcher was closed."),
                    Row("Time Played", Song, "You started", NoLength),
                    Row("Arrows Pressed, Perfects, Bads, Misses", Judgments, "You started",
                        "The same plays. Everything the Watcher sends has judgments."),
                    Row("Leaderboards: About"),
                    Row("Longest SSS Streak", "Plays in a row at SSS, from level 10 up. A Limbo Day's chart never ends it.", "You started",
                        NeverArrived),
                    Row("Leaderboards: Steps", StepFile, "You started", LevelAverage)
                }
            },
            {
                MixEnum.RiseArcade, new[]
                {
                    Row("Exact"),
                    Row("PUMBILITY, Leaderboards: Completion", BestScore, "The start", EverythingIsIn),
                    Row("Charts Passed, Perfect Games", "Your best score on each chart.", "The start", EverythingIsIn),
                    Row("Weekly Charts", Weekly, "29 November 2026", TypedCountsToo),
                    Row("Daily Step", Daily, "29 November 2026", TypedCountsToo),
                    Row("Leaderboards: At least"),
                    Row("Leaderboards: Plays, Days Played, Most Tries", Sent, "You started", "Plays made while the Watcher was closed."),
                    Row("Time Played", Song, "You started", NoLength),
                    Row("Arrows Pressed, Perfects, Bads, Misses", Judgments, "You started",
                        "The same plays. Everything the Watcher sends has judgments."),
                    Row("Leaderboards: About"),
                    Row("Longest SSS+ Streak", Streak, "You started", NeverArrived),
                    Row("Leaderboards: Steps", StepFile, "You started", LevelAverage)
                }
            }
        };
    }

    [Theory]
    [MemberData(nameof(EveryMix))]
    [Trait("Verifies", "NUMBERS-013")]
    [Trait("Verifies", "NUMBERS-012")]
    public void EveryBoardAndNumberOfTheMixIsExplained(MixEnum mix, string[][] expected)
    {
        var cut = Open(mix);

        Assert.Equal(new[] { "Number", "What it counts", "Since", "What it misses" }, Texts(cut.Find(".lb-how-head").Children));
        Assert.Equal(expected, cut.FindAll(".lb-how-kind, .lb-how:not(.lb-how-head)")
            .Select(row => row.ClassList.Contains("lb-how") ? Texts(row.Children) : new[] { Text(row) }));
        Assert.Equal("How It's Counted", cut.Find(".olb-section-nav a[aria-current=page]").TextContent.Trim());
        Assert.Equal("How It's Counted", cut.FindComponent<LeaderboardsTabTitle>().Instance.Page);
    }

    [Theory]
    [InlineData("ko-KR", "2026년 7월 30일", "2024년 6월")]
    [InlineData("es-MX", "30 de julio de 2026", "junio de 2024")]
    [Trait("Verifies", "NUMBERS-013")]
    [Trait("Verifies", "LANG-010")]
    public void TheDatesAreWrittenAsThePagesLanguageWritesThem(string culture, string playsSince, string weeklySince)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            var rows = Open(MixEnum.Phoenix).FindAll(".lb-how:not(.lb-how-head)").Select(row => Texts(row.Children)).ToArray();

            Assert.Equal(playsSince, rows.Single(row => row[0].StartsWith("Leaderboards: Plays,", StringComparison.Ordinal))[2]);
            Assert.Equal(weeklySince, rows.Single(row => row[0] == "Weekly Charts")[2]);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    private static string[] Signs(IRenderedComponent<HowItsCounted> cut) => Texts(cut.FindAll(".lb-kinds .cmp-tile"));

    [Fact]
    [Trait("Verifies", "NUMBERS-013")]
    [Trait("Verifies", "NUMBERS-014")]
    public void AVisitorSeesTheThreeSignsWithExamplesAndNothingOfTheirOwn()
    {
        var cut = Open();

        Assert.Equal(new[]
        {
            "Exact 16,420 Nothing after the number. It comes from best scores or from boards that were kept in full.",
            "Leaderboards: At least 245,300+ A plus sign. Every one of these was counted, but some plays never reach PIU Scores.",
            "Leaderboards: About ≈ 131,000 A wavy sign. Close, but it can be off either way."
        }, Signs(cut));
        Assert.Empty(cut.FindAll(".lb-panel"));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-013")]
    public void TheExamplesAreYourOwnWhenYouHaveAllThree()
    {
        SignIn();

        string[] Shown(PlayerFigures yours) => Open(yours: yours).FindAll(".lb-kinds .cmp-tile-num").Select(Text).ToArray();

        var all = Yours(1_590, 1_284);
        Assert.Equal(new[] { "17,828", "1,131,468+", "≈ 604,000" }, Shown(all));
        foreach (var missingOne in new[]
                 {
                     all with { Pumbility = 0 }, all with { Numbers = all.Numbers! with { ArrowsPressed = 0 } },
                     all with { Numbers = all.Numbers! with { Steps = 412 } }
                 })
            Assert.Equal(new[] { "16,420", "245,300+", "≈ 131,000" }, Shown(missingOne));
    }

    private static string[] History(IRenderedComponent<HowItsCounted> cut) =>
        Texts(cut.FindAll(".lb-panel h6, .lb-panel p, .lb-cover span, .lb-tips li"));

    private const string ImportOften =
        "Import at least once every 50 plays. PIUGAME only lists your last 50, so older ones are gone by the next import. Import Scores →";

    private const string KeepItOpen =
        "Keep the PIU Scores Watcher open while you play. It sends every play with its judgments. Community Tools →";

    [Fact]
    [Trait("Verifies", "NUMBERS-014")]
    public void YourPlayHistorySaysHowManyPlaysAreInAndHowManyImportsArrivedFull()
    {
        SignIn();

        var cut = Open(yours: Yours(1_590, 1_284, fullImports: 6));

        Assert.Equal(new[]
        {
            "Your Play History", "1,590 plays since 30 July 2026.", "1,284 with judgments", "306 without", ImportOften,
            "6 of your imports arrived with all 50 plays new, so a few plays before them are probably missing."
        }, History(cut));
        Assert.Equal("81% of your plays came with judgments", cut.Find(".lb-cover").GetAttribute("aria-label"));
        Assert.Equal("width:81%", cut.Find(".lb-cover .yes").GetAttribute("style"));
        Assert.Equal("/UploadPhoenixScores", cut.Find(".lb-tips a").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-014")]
    public void OneFullImportIsSpokenOfAsOne()
    {
        SignIn();

        Assert.Equal("1 of your imports arrived with all 50 plays new, so a few plays before it are probably missing.",
            History(Open(yours: Yours(305, 209, fullImports: 1)))[^1]);
    }

    [Theory]
    [InlineData(118, 118, new[] { "118 plays since your first Watcher play.", "118 with judgments" })]
    [InlineData(1, 1, new[] { "1 play since your first Watcher play.", "1 with judgments" })]
    [Trait("Verifies", "NUMBERS-014")]
    public void OnRiseTheWatcherIsWhatBringsPlays(int plays, int judged, string[] expected)
    {
        SignIn();

        var cut = Open(MixEnum.Rise, Yours(plays, judged));

        Assert.Equal(expected.Prepend("Your Play History").Append(KeepItOpen)
            .Append("Scores you type or upload count on every board, but they bring no plays, so they add nothing here."), History(cut));
        Assert.Equal("/CommunityTools", cut.Find(".lb-tips a").GetAttribute("href"));
    }

    [Theory]
    [InlineData(1, 1, new[] { "1 play since 30 July 2026.", "1 with judgments" })]
    [InlineData(5, 0, new[] { "5 plays since 30 July 2026.", "5 without" })]
    [InlineData(50, 1, new[] { "50 plays since 30 July 2026.", "1 with judgments", "49 without" })]
    [Trait("Verifies", "NUMBERS-014")]
    public void NoFullImportMeansNoLineAboutOneAndABarShowsOnlyWhatThereIs(int plays, int judged, string[] expected)
    {
        SignIn();

        Assert.Equal(expected.Prepend("Your Play History").Append(ImportOften), History(Open(yours: Yours(plays, judged))));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, ImportOften)]
    [InlineData(MixEnum.RiseArcade, KeepItOpen)]
    [Trait("Verifies", "NUMBERS-014")]
    public void WithNoPlaysYouAreToldWhatBringsThem(MixEnum mix, string line)
    {
        SignIn();

        Assert.Equal(new[] { "Your Play History", line }, History(Open(mix, new PlayerFigures { Pumbility = 900, Numbers = new NumberFigures() })));
        Assert.Equal(new[] { "Your Play History", line }, History(Open(mix)));
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [Trait("Verifies", "BOARDS-001")]
    public void AnOlderMixGoesToRankings(MixEnum mix)
    {
        var cut = Open(mix);

        Assert.EndsWith("/Leaderboards/Rankings", Nav.Uri);
        Assert.Empty(cut.Markup.Trim());
    }
}
