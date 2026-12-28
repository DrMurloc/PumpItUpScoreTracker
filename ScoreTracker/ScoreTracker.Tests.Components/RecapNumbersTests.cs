using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Recaps.Year2026.Numbers;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapNumbersTests : RecapTestBase
{
    private static readonly NumbersSlide AYearOfPlays = new(
        [new MixInNumbers(MixEnum.Phoenix2, 442, 452_671, 817), new MixInNumbers(MixEnum.Phoenix, 70, 73_690, 152), new MixInNumbers(MixEnum.Rise, 44, 45_415, 83)],
        false)
    {
        PercentOfPlayersWithFewerSteps = 66, Judged = new JudgedPlays(484, 473_212, 16_510, 8_316, 3_437, 5_923),
        LongestCombo = new LongestCombo(2_606, MixEnum.Phoenix2, LogIn.Id), Passes = 435,
        Grades = new Dictionary<PhoenixLetterGrade, int>
        {
            [PhoenixLetterGrade.SSSPlus] = 90, [PhoenixLetterGrade.SSS] = 65, [PhoenixLetterGrade.AA] = 23, [PhoenixLetterGrade.B] = 1, [PhoenixLetterGrade.D] = 2,
            [PhoenixLetterGrade.F] = 1
        },
        Plates = new Dictionary<PhoenixPlate, int> { [PhoenixPlate.PerfectGame] = 9, [PhoenixPlate.MarvelousGame] = 182, [PhoenixPlate.RoughGame] = 11 },
        Time = new TimeInNumbers(494, 38, 41)
        {
            MinutesAtTheArcade = 3_833, LongestSession = new SessionInNumbers(403, 32, 27_883),
            DayWithTheMostSteps = new DayInNumbers(new DateOnly(2026, 8, 6), 34_460), Months = [new MonthInNumbers(7, 53), new MonthInNumbers(8, 226)]
        },
        Levels = new Dictionary<ChartType, IReadOnlyDictionary<int, int>>
        {
            [ChartType.Single] = new Dictionary<int, int> { [21] = 95, [20] = 70 }, [ChartType.Double] = new Dictionary<int, int> { [21] = 41, [18] = 58 }
        },
        CoOps = 12, Songs = 250, Charts = 377, Artists = 141, StepArtists = 31, PerfectGames = 9, WithoutABadOrAMiss = 50, Points = 176_357_082
    };

    private static NumbersSlide OnOneMix(MixEnum mix, int plays, int steps, int minutes, bool isOnKeyboard = false)
    {
        return new NumbersSlide([new MixInNumbers(mix, plays, steps, minutes)], isOnKeyboard) { Passes = plays, Songs = 1, Charts = 1 };
    }

    private IElement TheMachine(NumbersSlide slide)
    {
        return Draw(Opened(DeckOf() with { Numbers = slide }, charts: LogIn)).Find(".numbers");
    }

    private IElement ThePageBehind(NumbersSlide slide)
    {
        return Behind(Draw(Opened(DeckOf() with { Numbers = slide }, charts: LogIn)), "sh-numbers");
    }

    private static string Said(IElement place)
    {
        return string.Join(' ', LabelsIn(place).Append(Words(place)));
    }

    private static IElement Group(IElement page, string name)
    {
        return page.QuerySelector($".grp.{name}")!;
    }

    private static IEnumerable<string> LinesOf(IElement group)
    {
        foreach (var about in group.QuerySelectorAll("small")) about.Insert(AdjacentPosition.BeforeBegin, " ");
        return group.QuerySelectorAll(".ln").Select(line => string.Join(" | ", line.Children.Select(Words).Where(words => words.Length > 0)));
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    public void OnTheMachineStandTheMixesTheStepsTheSongsAndThePlayTime()
    {
        var machine = TheMachine(AYearOfPlays);

        Assert.Equal("Phoenix 2 442 plays", PartByPart(machine.QuerySelector(".mn")!));
        Assert.Equal(["Phoenix 70", "Rise 44"], machine.QuerySelectorAll(".ot li").Select(PartByPart));
        Assert.Equal("571,776 steps", Said(machine.QuerySelector("h2")!));
        Assert.Equal("More than 66% of players.", Words(machine.QuerySelector(".frt p")!));
        Assert.Equal("250 songs", Said(machine.QuerySelector(".sa")!));
        Assert.Equal("17.5 hours of music", Said(machine.QuerySelector(".sb")!));
        Assert.Equal((2, 0), (machine.QuerySelectorAll(".flo .pad.pd").Length, machine.QuerySelectorAll(".flo .kb").Length));
        Assert.Equal("sh-numbers", machine.QuerySelector("button.door")!.GetAttribute("data-sheet"));
    }

    [Theory]
    [Trait("Verifies", "Y26-023")]
    [InlineData(1, "1 minute of music")]
    [InlineData(99, "99 minutes of music")]
    [InlineData(100, "1.7 hours of music")]
    [InlineData(120, "2 hours of music")]
    [InlineData(5_999, "100 hours of music")]
    [InlineData(7_919, "132 hours of music")]
    public void PlayTimeIsSaidInMinutesUnderAHundredAndInHoursFromThereOn(int minutes, string says)
    {
        Assert.Equal(says, Said(TheMachine(OnOneMix(MixEnum.Phoenix2, 3, 1_217, minutes)).QuerySelector(".sb")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    public void OneMixStandsAloneOnTheSignAndFromFiveOnTheLastRowAddsThemUp()
    {
        MixInNumbers[] five =
        [
            new(MixEnum.Phoenix, 8, 6_080, 16), new(MixEnum.XX, 4, 0, 2), new(MixEnum.Fiesta2, 3, 0, 0), new(MixEnum.FiestaEx, 2, 0, 0), new(MixEnum.Fiesta, 1, 0, 0)
        ];

        var alone = TheMachine(OnOneMix(MixEnum.Phoenix2, 1, 1, 6));

        Assert.Equal("Phoenix 2", Words(alone.QuerySelector(".sgn")!));
        Assert.Equal("1 step", Said(alone.QuerySelector("h2")!));
        Assert.Null(alone.QuerySelector(".frt p"));
        Assert.Equal(["XX 4", "Fiesta 2 3", "Fiesta EX 2"], TheMachine(AYearOfPlays with { Mixes = five[..4] }).QuerySelectorAll(".ot li").Select(PartByPart));
        var together = TheMachine(AYearOfPlays with { Mixes = five }).QuerySelectorAll(".ot li");
        Assert.Equal(["XX 4", "Fiesta 2 3", "2 more 3"], together.Select(PartByPart));
        Assert.Equal("sh-numbers", Assert.Single(together.SelectMany(mix => mix.QuerySelectorAll("button"))).GetAttribute("data-sheet"));
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    public void AKeyboardLiesInFrontForWhoIsOnOne()
    {
        var machine = TheMachine(OnOneMix(MixEnum.Rise, 38, 30_196, 73, true));

        Assert.Equal((0, 1), (machine.QuerySelectorAll(".flo .pad").Length, machine.QuerySelectorAll(".flo .kb").Length));
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    public void TheScreenShowsTheJudgmentsFirstAndHasALampForEachOfItsTwoSides()
    {
        var screen = TheMachine(AYearOfPlays).QuerySelector(".scr")!;

        Assert.Equal(["Perfect 473,212", "Great 16,510", "Good 8,316", "Bad 3,437", "Miss 5,923"],
            screen.QuerySelectorAll(".jd .row").Select(row => $"{Words(row)} {LabelsIn(row).Single()}"));
        Assert.Equal(5, screen.QuerySelectorAll(".ln i").Length);
        Assert.Equal("Max Combo 2,606", $"{Words(screen.QuerySelector(".cb")!)} {LabelsIn(screen.QuerySelector(".cb")!).Single()}");
        Assert.Equal(["From 484 of 556 plays", "From 182 passes"], screen.QuerySelectorAll(".nt").Select(Words));
        Assert.Equal([("Judgments", true), ("Grades and plates", false)],
            screen.QuerySelectorAll("input[name=numbers-side]").Select(lamp => (lamp.GetAttribute("aria-label")!, lamp.HasAttribute("checked"))));
        Assert.DoesNotContain("solo", screen.ClassList);
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    public void GradesAndPlatesStandBestFirstInPairsAndWhatNeverCameUpLeavesItsPlaceDark()
    {
        var cells = TheMachine(AYearOfPlays).QuerySelectorAll(".two .ce")
            .Select(cell => (cell.QuerySelector("b")!.TextContent, LabelsIn(cell).Single(), string.Join(' ', cell.GetAttribute("style")!.Split(';')[..2]))).ToArray();

        Assert.Equal([
            ("SSS+", "90", "--r:1 --c:1"), ("SSS", "65", "--r:1 --c:3"), ("AA", "23", "--r:2 --c:3"), ("B", "1", "--r:3 --c:1"), ("D", "2", "--r:3 --c:3"),
            ("F", "1", "--r:4 --c:1"), ("PG", "9", "--r:1 --c:5"), ("MG", "182", "--r:2 --c:5"), ("RG", "11", "--r:3 --c:5")
        ], cells);
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    public void RisesOwnMarksStandWithoutAPlusBesideThem()
    {
        var screen = TheMachine(OnOneMix(MixEnum.Rise, 3, 900, 6, true) with
        {
            PlatesOf = MixEnum.Rise, Grades = new Dictionary<PhoenixLetterGrade, int> { [PhoenixLetterGrade.SSS] = 2 },
            Plates = new Dictionary<PhoenixPlate, int> { [PhoenixPlate.PerfectGame] = 1, [PhoenixPlate.UltimateGame] = 1, [PhoenixPlate.SuperbGame] = 1 }
        }).QuerySelector(".scr")!;

        Assert.Equal(["PG Perfect Game", "FC Full Combo", "NM No Miss"], screen.QuerySelectorAll(".gr:last-child .ce").Select(PartByPart));
        Assert.Contains("np1", screen.QuerySelector(".bd")!.ClassList);
        Assert.Contains("solo", screen.ClassList);
        Assert.Empty(screen.QuerySelectorAll("input"));
        Assert.Equal("From 2 passes", Words(screen.QuerySelector(".nt")!));
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    public void SomebodyWhoPassedNothingAndWasNeverJudgedReadsHowManySongsTheyFailed()
    {
        var screen = TheMachine(OnOneMix(MixEnum.Phoenix2, 7, 0, 14) with { Passes = 0 }).QuerySelector(".scr")!;

        Assert.Equal("Stage Break 7", $"{Words(screen)} {LabelsIn(screen).Single()}");
        Assert.Contains("solo", screen.ClassList);
    }

    [Theory]
    [Trait("Verifies", "Y26-024")]
    [InlineData("en-US", "5,923")]
    [InlineData("es-ES", "5.923")]
    [InlineData("fr-FR", "5\u202f923")]
    public void ACounterHasAPlaceForEveryDigitOfTheLongestAndTheOnesItDoesNotNeedAreDark(string language, string number)
    {
        In(language);

        var miss = TheMachine(AYearOfPlays).QuerySelectorAll(".jd .row").Last().QuerySelector(".ct")!;

        Assert.Equal((number, "5923"), (miss.GetAttribute("aria-label"), miss.GetAttribute("data-of")));
        Assert.Equal(["d z", "d z", "d", "d", "d", "d"], miss.QuerySelectorAll(".d").Select(digit => digit.ClassName!));
        Assert.Equal(["#rc-g48", "#rc-g48", "#rc-g53-ink", "#rc-g57-ink", "#rc-g50-ink", "#rc-g51-ink"], miss.QuerySelectorAll(".d").Select(digit => digit.GetAttribute("href")));
        Assert.Equal(language == "fr-FR" ? 0 : 1, miss.QuerySelectorAll(".m").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void ThePageBehindListsEveryGroupInItsOrder()
    {
        var page = ThePageBehind(AYearOfPlays);

        Assert.Equal("The machine kept count.", Words(page.QuerySelector("h2")!));
        Assert.Equal("Every play on record, on every mix.", Words(page.QuerySelector(".said")!));
        Assert.Equal(["Mixes", "Judgments", "Time", "Letter grades", "Plates", "Levels", "Months", "The rest"], page.QuerySelectorAll("h3").Select(Words));
        Assert.Equal(["Mixes | Plays | Steps | Play time", "Phoenix 2 | 442 | 452,671 | 13 h 37 min", "Phoenix | 70 | 73,690 | 2 h 32 min",
            "Rise | 44 | 45,415 | 1 h 23 min", "2026 | 556 | 571,776 | 17 h 32 min"], LinesOf(Group(page, "mixes")));
        Assert.Equal(["Perfect | 473,212 | 93.3%", "Great | 16,510 | 3.3%", "Good | 8,316 | 1.6%", "Bad | 3,437 | 0.7%", "Miss | 5,923 | 1.2%", "Steps | 507,398"],
            LinesOf(Group(page, "judged")));
        Assert.Equal(["Plays with a date | 494", "Days | 38", "Sessions | 41", "At the arcade | 63 h 53 min", "Longest session 32 plays, 27,883 steps | 6 h 43 min",
            "Most steps in a day August 6 | 34,460"], LinesOf(Group(page, "time")));
        Assert.Equal(["SSS+ | 90", "SSS | 65", "AA | 23", "B | 1", "D | 2", "F | 1"], LinesOf(Group(page, "grades")));
        Assert.Equal(["Perfect Game | 9", "Marvelous Game | 182", "Rough Game | 11"], LinesOf(Group(page, "plates")));
        Assert.Equal(["Levels | Singles | Doubles", "21 | 95 | 41", "20 | 70", "18 | 58", "Plays | 165 | 99", "Co-ops | 12"], LinesOf(Group(page, "levels")));
        Assert.Equal(["July | 53", "August | 226"], LinesOf(Group(page, "months")));
        Assert.Equal(["Songs | 250", "Charts | 377", "Artists | 141", "Step artists | 31", "Passes | 435", "Fails | 121", "Perfect Games | 9", "Average level | 20.1",
            "Longest combo Log In S20 | 2,606", "No Bads, no Misses | 50", "Average pass | 968,994", "All your passes, added up | 176,357,082"], LinesOf(Group(page, "rest")));
        Assert.Equal(["484 of 556 plays", "On every mix", "182 passes", "202 passes", "Plays"], page.QuerySelectorAll(".hd span").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void TheBiggestOfASpreadIsMarkedWhenItStandsAlone()
    {
        var page = ThePageBehind(AYearOfPlays);

        Assert.Equal("Marvelous Game 182", PartByPart(Group(page, "plates").QuerySelector(".top")!));
        Assert.Equal("--v:4.9%", Group(page, "plates").QuerySelector("i")!.GetAttribute("style"));
        Assert.Equal("95", Words(Group(page, "levels").QuerySelector(".top")!));
        Assert.Null(Group(ThePageBehind(AYearOfPlays with { Plates = new Dictionary<PhoenixPlate, int> { [PhoenixPlate.FairGame] = 4, [PhoenixPlate.RoughGame] = 4 } }), "plates")
            .QuerySelector(".top"));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void OnRiseAloneTheGameKeptCountAndAGroupWithNothingToSayIsLeftOut()
    {
        var page = ThePageBehind(OnOneMix(MixEnum.Rise, 1, 0, 0, true) with { CoOps = 1 });

        Assert.Equal("The game kept count.", Words(page.QuerySelector("h2")!));
        Assert.Equal("Every play on record.", Words(page.QuerySelector(".said")!));
        Assert.Equal(["Mix", "The rest"], page.QuerySelectorAll("h3").Select(Words));
        Assert.Equal(["Mix | Plays | Steps | Play time", "Rise | 1"], LinesOf(Group(page, "mixes")));
        Assert.Equal(["Songs | 1", "Charts | 1", "Co-ops | 1", "Passes | 1"], LinesOf(Group(page, "rest")));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void ALongestSessionOfOneSongHasNoLineAboutIt()
    {
        var page = ThePageBehind(OnOneMix(MixEnum.Phoenix2, 2, 1_900, 4) with { Time = new TimeInNumbers(2, 1, 2) { LongestSession = new SessionInNumbers(3, 1, 900) } });

        Assert.Equal(["Days | 1", "Sessions | 2", "Longest session | 3 min"], LinesOf(Group(page, "time")));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void HoweverManyMixesThereAreEachHasALineOfItsOwn()
    {
        MixInNumbers[] mixes = [.. Enumerable.Range(0, 7).Select(i => new MixInNumbers(MixEnum.Phoenix2, 10 - i, 1_000, 60 + i))];

        Assert.Equal(["10 | 1,000 | 1 h", "9 | 1,000 | 1 h 1 min", "8 | 1,000 | 1 h 2 min", "7 | 1,000 | 1 h 3 min", "6 | 1,000 | 1 h 4 min", "5 | 1,000 | 1 h 5 min",
                "4 | 1,000 | 1 h 6 min", "2026 | 49 | 7,000 | 7 h 21 min"],
            LinesOf(Group(ThePageBehind(AYearOfPlays with { Mixes = mixes }), "mixes")).Skip(1).Select(line => line.Replace("Phoenix 2 | ", string.Empty)));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void TwoShortListsStandSideBySideAndLongerNamesOneUnderTheOther()
    {
        var (songs, passes) = (new LineOfNumbers("Songs", "250"), new LineOfNumbers("Passes", "435"));

        Assert.NotNull(Group(ThePageBehind(AYearOfPlays), "rest").QuerySelector(".pr"));
        Assert.Equal((true, 3), SideBySide(songs, passes));
        Assert.Equal((false, 4), SideBySide(songs with { Name = "Whoever wrote the steps" }, passes));

        (bool, int) SideBySide(LineOfNumbers left, LineOfNumbers right)
        {
            var group = new LinesOfNumbers("rest", "The rest", string.Empty, []) { OnTheLeft = [left], OnTheRight = [right] };
            return (group.StandSideBySide, group.Height);
        }
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void TheGroupsFillTheColumnsSoThatThePageStaysShort()
    {
        int[] heights = [6, 8, 9, 3];

        Assert.Equal([(1, 1), (7, 1), (15, 1), (24, 1)], PlacesOnThePage.InColumns(1, heights));
        Assert.Equal([(1, 1), (1, 2), (7, 1), (9, 2)], PlacesOnThePage.InColumns(2, heights));
        Assert.Equal([(1, 1), (1, 2), (1, 3), (7, 1)], PlacesOnThePage.InColumns(3, heights));
        Assert.Equal([(1, 1), (1, 2)], PlacesOnThePage.InColumns(3, heights[..2]));
    }
}
