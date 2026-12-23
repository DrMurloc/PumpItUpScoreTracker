using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlayerNumbersTests
{
    private const int TopGrade = 996_000;

    private static readonly DateTimeOffset Evening = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly Chart D22 = Chart(22, ChartType.Double, 1000);

    private readonly List<ScoreJournalEntry> _plays = new();
    private readonly List<ScoreJournalEntry> _earlierJudgedPlays = new();
    private readonly List<RecordedPhoenixScore> _records = new();
    private readonly List<PassOutsidePlays> _passedOutsidePlays = new();
    private readonly List<HoldTickChartStat> _holdTicks = new();
    private readonly List<LimboDay> _limboDays = new();
    private readonly List<WeekEntry> _weekly = new();
    private readonly List<DayEntry> _daily = new();

    private static Chart Chart(int level, ChartType type = ChartType.Single, int? noteCount = null,
        int seconds = 120)
    {
        var chart = new ChartBuilder().WithType(type).WithLevel(level).WithNoteCount(noteCount).Build();
        return chart with { Song = chart.Song with { Duration = TimeSpan.FromSeconds(seconds) } };
    }

    private static PlayBuilder Play(Chart chart, int minute = 0)
    {
        return new PlayBuilder().On(chart).At(Evening.AddMinutes(minute));
    }

    private IReadOnlyList<PlayerNumber> WorkOut(MixEnum mix, params Chart[] charts)
    {
        return PlayerNumbers.WorkOut(new StoredScores(_records, _plays, _earlierJudgedPlays, _passedOutsidePlays),
            new ChallengeEntries(_weekly, _daily), Array.Empty<RecordedPhoenixScore>(),
            new MixFacts(mix, charts, _holdTicks, _limboDays));
    }

    private PlayerNumber WorkOut(PlayerNumberKind kind, params Chart[] charts)
    {
        return WorkOut(MixEnum.Phoenix2, charts).Single(n => n.Kind == kind);
    }

    private void GivenHoldTicks(int level, params double[] shares)
    {
        _holdTicks.AddRange(shares.Select(share =>
            new HoldTickChartStat(Guid.NewGuid(), "Song", ChartType.Single, level, 1000, (int)(share * 1000), share)));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void AFirstImportsUndatedScoresAddNoPlaysNoDaysAndNoHours()
    {
        var charts = Enumerable.Range(0, 1238).Select(_ => Chart(18, noteCount: 1000)).ToArray();
        var importStarted = Evening;
        var undated = charts.Take(1200).Select((chart, i) => new KeptRow(
            new PlayBuilder().On(chart).At(importStarted.AddSeconds(20 + i)), importStarted));
        var recent = charts.Skip(1200).Select((chart, i) => new KeptRow(
            new PlayBuilder().On(chart).At(importStarted.AddDays(-1).AddMinutes(-3 * i)).Judged(), importStarted));

        var numbers = PlayerNumbers.WorkOut(
            PlayPolicy.Classify(Array.Empty<RecordedPhoenixScore>(), undated.Concat(recent),
                charts.ToDictionary(c => c.Id)),
            new ChallengeEntries(_weekly, _daily), Array.Empty<RecordedPhoenixScore>(),
            new MixFacts(MixEnum.Phoenix, charts, _holdTicks, _limboDays)).ToDictionary(n => n.Kind, n => n.Value);

        Assert.Equal(38, numbers[PlayerNumberKind.Plays]);
        Assert.Equal(1, numbers[PlayerNumberKind.DaysPlayed]);
        Assert.Equal(38 * 120, numbers[PlayerNumberKind.TimePlayed]);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void PlaysOfALimboDaysChartCountLikeAnyOther()
    {
        var easy = Chart(8, noteCount: 300);
        _limboDays.Add(new LimboDay(easy.Id, new DateTimeOffset(2026, 12, 4, 5, 0, 7, TimeSpan.Zero)));
        for (var i = 0; i < 6; i++) _plays.Add(Play(easy, i * 3).Scoring(300_000).Judged(new(100, 50, 25, 25, 100)));

        Assert.Equal(6, WorkOut(PlayerNumberKind.Plays, easy).Value);
        Assert.Equal(6 * 120, WorkOut(PlayerNumberKind.TimePlayed, easy).Value);
        Assert.Equal(6 * 200, WorkOut(PlayerNumberKind.ArrowsPressed, easy).Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-002")]
    public void EveryPlayIsAPlayAndOnlyTheJudgedOnesAddArrows()
    {
        for (var i = 0; i < 40; i++)
            _plays.Add(i < 31 ? Play(D22, i * 3).Judged(new(900, 40, 5, 2, 3)) : Play(D22, i * 3));

        Assert.Equal(new PlayerNumber(PlayerNumberKind.Plays, 40, 40), WorkOut(PlayerNumberKind.Plays, D22));
        Assert.Equal(new PlayerNumber(PlayerNumberKind.JudgedPlays, 31, 31), WorkOut(PlayerNumberKind.JudgedPlays, D22));
        Assert.Equal(new PlayerNumber(PlayerNumberKind.ArrowsPressed, 31 * 947, 31),
            WorkOut(PlayerNumberKind.ArrowsPressed, D22));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-002")]
    public void EachJudgmentAddsUpOverTheJudgedPlays()
    {
        _plays.Add(Play(D22).Judged(new(900, 40, 5, 2, 3)));
        _plays.Add(Play(D22, 4).StageBroken().Judged(new(300, 60, 20, 11, 51)));

        var numbers = WorkOut(MixEnum.RiseArcade, D22).ToDictionary(n => n.Kind, n => n.Value);

        Assert.Equal(947 + 391, numbers[PlayerNumberKind.ArrowsPressed]);
        Assert.Equal(1200, numbers[PlayerNumberKind.Perfects]);
        Assert.Equal(13, numbers[PlayerNumberKind.Bads]);
        Assert.Equal(54, numbers[PlayerNumberKind.Misses]);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public void JudgedPlaysFromBeforeEveryPlayWasKeptAddTheirJudgmentsAndNothingElse()
    {
        _earlierJudgedPlays.Add(Play(D22, -60 * 24 * 130).Judged(new(900, 40, 5, 2, 3)));
        _plays.Add(Play(D22).Judged(new(900, 40, 5, 2, 3)));

        Assert.Equal(new PlayerNumber(PlayerNumberKind.ArrowsPressed, 2 * 947, 2),
            WorkOut(PlayerNumberKind.ArrowsPressed, D22));
        Assert.Equal(1, WorkOut(PlayerNumberKind.Plays, D22).Value);
        Assert.Equal(1, WorkOut(PlayerNumberKind.JudgedPlays, D22).Value);
        Assert.Equal(1, WorkOut(PlayerNumberKind.DaysPlayed, D22).Value);
        Assert.Equal(120, WorkOut(PlayerNumberKind.TimePlayed, D22).Value);
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-002")]
    [InlineData("2026-12-04T22:00:00Z", "2026-12-05T03:00:00Z", 1)]
    [InlineData("2026-12-05T04:59:59Z", "2026-12-05T05:00:00Z", 2)]
    [InlineData("2026-12-05T14:00:00+09:00", "2026-12-05T23:59:59Z", 1)]
    public void ADayRunsFromFiveUtcToFiveUtc(string first, string second, int days)
    {
        _plays.Add(new PlayBuilder().On(D22).At(DateTimeOffset.Parse(first)));
        _plays.Add(new PlayBuilder().On(D22).At(DateTimeOffset.Parse(second)));

        Assert.Equal(new PlayerNumber(PlayerNumberKind.DaysPlayed, days, 2), WorkOut(PlayerNumberKind.DaysPlayed, D22));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-002")]
    public void StageBreaksAndRoughGamesAreCountedAmongThePlays()
    {
        _plays.Add(Play(D22).WithPlate(PhoenixPlate.RoughGame));
        _plays.Add(Play(D22, 4).WithPlate(PhoenixPlate.FairGame));
        _plays.Add(Play(D22, 8).Broken());
        _plays.Add(Play(D22, 12).StageBroken());
        _plays.Add(Play(D22, 16).StageBroken());
        _plays.Add(Play(D22, 20).Broken().WithPlate(PhoenixPlate.RoughGame));

        Assert.Equal(1, WorkOut(PlayerNumberKind.RoughGames, D22).Value);
        Assert.Equal(2, WorkOut(PlayerNumberKind.StageBreaks, D22).Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-002")]
    public void PerfectGamesFullCombosAndCoOpPassesComeFromTheRecords()
    {
        var coOp = Chart(3, ChartType.CoOp);

        void Record(Chart chart, int score, PhoenixPlate? plate, bool isBroken = false) => _records.Add(
            new RecordedPhoenixScore(chart.Id, score, plate, isBroken, Evening));

        Record(D22, 1_000_000, PhoenixPlate.PerfectGame);
        Record(D22, 1_000_000, null);
        Record(D22, 999_999, PhoenixPlate.UltimateGame);
        Record(D22, 998_000, PhoenixPlate.SuperbGame);
        Record(coOp, 950_000, PhoenixPlate.FairGame);
        Record(coOp, 850_000, null, isBroken: true);

        Assert.Equal(2, WorkOut(MixEnum.Rise, D22, coOp).Single(n => n.Kind == PlayerNumberKind.PerfectGames).Value);
        Assert.Equal(2, WorkOut(MixEnum.Rise, D22, coOp).Single(n => n.Kind == PlayerNumberKind.FullCombos).Value);
        Assert.Equal(1, WorkOut(PlayerNumberKind.CoOpPasses, D22, coOp).Value);
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-003")]
    [InlineData(1000, 500, 60)]
    [InlineData(1000, 1000, 120)]
    [InlineData(1000, 1200, 120)]
    [InlineData(1000, null, 0)]
    [InlineData(null, 500, 0)]
    [InlineData(0, 500, 0)]
    public void AStageBreakIsTimedUpToWhereItEnded(int? noteCount, int? judged, double seconds)
    {
        var chart = Chart(23, ChartType.Double, noteCount);
        var stageBreak = Play(chart).StageBroken();
        if (judged != null) stageBreak.Judged(new(judged.Value - 60, 5, 2, 2, 51));
        _plays.Add(stageBreak);

        Assert.Equal(new PlayerNumber(PlayerNumberKind.TimePlayed, seconds, seconds > 0 ? 1 : 0),
            WorkOut(PlayerNumberKind.TimePlayed, chart));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-003")]
    public void APlayThatReachedTheLastNoteAddsItsWholeSongAndASongWithNoLengthNothing()
    {
        var noLength = Chart(20, seconds: 0);
        _plays.Add(Play(D22));
        _plays.Add(Play(D22, 4).Broken());
        _plays.Add(Play(noLength, 8));

        Assert.Equal(new PlayerNumber(PlayerNumberKind.TimePlayed, 240, 2),
            WorkOut(PlayerNumberKind.TimePlayed, D22, noLength));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-004")]
    public void TheHardestPassTookFortyOnePlays()
    {
        var s26 = Chart(26);
        for (var i = 0; i < 40; i++) _plays.Add(i % 2 == 0 ? Play(s26, i * 3).Broken() : Play(s26, i * 3).StageBroken());
        _plays.Add(Play(s26, 120));
        _plays.Add(Play(s26, 123).Broken());
        _plays.Add(Play(s26, 126));
        _plays.Add(Play(D22, 129).Broken());
        _plays.Add(Play(D22, 132));

        Assert.Equal(new PlayerNumber(PlayerNumberKind.MostTries, 41, 41, s26.Id),
            WorkOut(PlayerNumberKind.MostTries, s26, D22));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-004")]
    public void AChartNeverPassedOrPassedOutsideThePlaysIsntAmongThoseCounted()
    {
        var neverPassed = Chart(25);
        var passedBefore = Chart(21);
        _passedOutsidePlays.Add(new PassOutsidePlays(passedBefore.Id, 950_000));
        for (var i = 0; i < 12; i++)
        {
            _plays.Add(Play(neverPassed, i * 6).Broken());
            _plays.Add(Play(passedBefore, i * 6 + 3).Broken());
        }

        _plays.Add(Play(passedBefore, 80));
        Assert.Equal(new PlayerNumber(PlayerNumberKind.MostTries, 0, 0),
            WorkOut(PlayerNumberKind.MostTries, neverPassed, passedBefore));

        _plays.Add(Play(D22, 84));
        Assert.Equal(new PlayerNumber(PlayerNumberKind.MostTries, 1, 1, D22.Id),
            WorkOut(PlayerNumberKind.MostTries, neverPassed, passedBefore, D22));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-004")]
    public void OfTwoChartsThatTookTheSameTheOnePassedLastIsNamed()
    {
        var passedFirst = Chart(21);
        var passedLast = Chart(20);
        _plays.Add(Play(passedLast).Broken());
        _plays.Add(Play(passedFirst, 3).Broken());
        _plays.Add(Play(passedFirst, 6));
        _plays.Add(Play(passedLast, 9));

        Assert.Equal(passedLast.Id, WorkOut(PlayerNumberKind.MostTries, passedFirst, passedLast).ChartId);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-014")]
    public void AnImportArrivedFullWhenItKeptFiftyJudgedPlays()
    {
        IEnumerable<ScoreJournalEntry> Kept(int count, bool judged = true, string source = ScoreJournalEntry.OfficialImportSource,
            Guid? session = null)
        {
            var id = session ?? Guid.NewGuid();
            for (var i = 0; i < count; i++)
            {
                var play = Play(D22, i * 3).From(source).In(id);
                yield return judged ? play.Judged() : play;
            }
        }

        var almostFull = Guid.NewGuid();
        _earlierJudgedPlays.AddRange(Kept(50));
        _plays.AddRange(Kept(64));
        _plays.AddRange(Kept(49, session: almostFull));
        _plays.AddRange(Kept(20, judged: false, session: almostFull));
        _plays.AddRange(Kept(60, source: "api:some-tool"));

        Assert.Equal(new PlayerNumber(PlayerNumberKind.FullImports, 2), WorkOut(PlayerNumberKind.FullImports, D22));
    }

    private void GivenPlaysAtTheTopGrade(Chart chart, int count)
    {
        for (var i = 0; i < count; i++) _plays.Add(Play(chart, _plays.Count * 3).Scoring(TopGrade).Judged());
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-005")]
    public void ALimboDaysChartOnItsDayNeitherCountsNorEndsTheStreak()
    {
        var limbo = Chart(12);
        _limboDays.Add(new LimboDay(limbo.Id, new DateTimeOffset(2026, 12, 4, 5, 0, 7, TimeSpan.Zero)));
        GivenPlaysAtTheTopGrade(D22, 12);
        _plays.Add(Play(limbo, _plays.Count * 3).Scoring(310_000).Judged());
        GivenPlaysAtTheTopGrade(D22, 3);

        Assert.Equal(15, WorkOut(PlayerNumberKind.LongestStreak, D22, limbo).Value);

        _plays[12] = _plays[12] with { OccurredAt = Evening.AddHours(10) };
        Assert.Equal(12, WorkOut(PlayerNumberKind.LongestStreak, D22, limbo).Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-005")]
    public void AStageBreakEndsTheStreak()
    {
        GivenPlaysAtTheTopGrade(D22, 7);
        _plays.Add(Play(D22, _plays.Count * 3).StageBroken());
        GivenPlaysAtTheTopGrade(D22, 4);

        Assert.Equal(new PlayerNumber(PlayerNumberKind.LongestStreak, 7, 7),
            WorkOut(PlayerNumberKind.LongestStreak, D22));
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-005")]
    [InlineData(22, ChartType.Double, 994_999, false, true, true)]
    [InlineData(22, ChartType.Double, TopGrade, true, true, true)]
    [InlineData(10, ChartType.Single, 994_999, false, true, true)]
    [InlineData(22, ChartType.Double, 994_999, false, false, false)]
    [InlineData(9, ChartType.Single, 994_999, false, true, false)]
    [InlineData(2, ChartType.CoOp, 994_999, false, true, false)]
    public void WhatEndsAStreakAndWhatIsntPartOfOne(int level, ChartType type, int score, bool isBroken, bool judged,
        bool ends)
    {
        var chart = Chart(level, type);
        GivenPlaysAtTheTopGrade(D22, 5);
        var between = Play(chart, _plays.Count * 3).Scoring(score);
        if (isBroken) between.Broken();
        if (judged) between.Judged();
        _plays.Add(between);
        GivenPlaysAtTheTopGrade(D22, 4);

        Assert.Equal(ends ? 5 : 9, WorkOut(PlayerNumberKind.LongestStreak, D22, chart).Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-005")]
    public void AStreakKeepsItsLowestAndHighestLevelAndOfTwoAsLongTheLaterOneStands()
    {
        var s18 = Chart(18);
        var s20 = Chart(20);
        GivenPlaysAtTheTopGrade(s18, 2);
        _plays.Add(Play(D22, _plays.Count * 3).Scoring(900_000).Judged());
        GivenPlaysAtTheTopGrade(s20, 1);
        GivenPlaysAtTheTopGrade(D22, 1);

        Assert.Equal(new PlayerNumber(PlayerNumberKind.StreakLowestLevel, 20, 2),
            WorkOut(PlayerNumberKind.StreakLowestLevel, s18, s20, D22));
        Assert.Equal(new PlayerNumber(PlayerNumberKind.StreakHighestLevel, 22, 2),
            WorkOut(PlayerNumberKind.StreakHighestLevel, s18, s20, D22));
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-005")]
    [InlineData(MixEnum.Phoenix, 0)]
    [InlineData(MixEnum.Phoenix2, 0)]
    [InlineData(MixEnum.RiseArcade, 0)]
    [InlineData(MixEnum.Rise, 1)]
    public void TheTopGradeIsTheMixsOwn(MixEnum mix, int streak)
    {
        _plays.Add(Play(D22).Scoring(990_000).Judged());

        var numbers = WorkOut(mix, D22);

        Assert.Equal(streak, numbers.Single(n => n.Kind == PlayerNumberKind.LongestStreak).Value);
        Assert.Equal(streak, numbers.Count(n => n.Kind == PlayerNumberKind.StreakLowestLevel));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-006")]
    public void AChartOfHalfHoldTicksAddsHalfItsArrowsToTheSteps()
    {
        _holdTicks.Add(new HoldTickChartStat(D22.Id, "Song", ChartType.Double, 22, 1000, 500, .5));
        _plays.Add(Play(D22).Judged(new(1100, 80, 15, 5, 40)));

        Assert.Equal(1200, WorkOut(PlayerNumberKind.ArrowsPressed, D22).Value);
        Assert.Equal(new PlayerNumber(PlayerNumberKind.Steps, 600, 1), WorkOut(PlayerNumberKind.Steps, D22));
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-006")]
    [InlineData(20, ChartType.Double, .4)]
    [InlineData(21, ChartType.Single, .3)]
    [InlineData(3, ChartType.CoOp, .3)]
    public void AChartWithNoShareTakesItsLevelsAverageOrEveryCharts(int level, ChartType type, double share)
    {
        GivenHoldTicks(20, .2, .3, .4, .5, .6);
        GivenHoldTicks(21, .1, .1, .2, .1);
        GivenHoldTicks(3, .5);
        var unmeasured = Chart(level, type);
        _plays.Add(Play(unmeasured).Judged(new(1000, 0, 0, 0, 0)));

        Assert.Equal(1000 * (1 - share), WorkOut(PlayerNumberKind.Steps, unmeasured).Value, 6);
    }

    public static TheoryData<MixEnum, string[]> NumbersOfEachMix()
    {
        var everywhere = new[]
        {
            "ArrowsPressed", "Steps", "Perfects", "Bads", "TimePlayed", "Plays", "JudgedPlays", "DaysPlayed",
            "MostTries", "LongestStreak", "StreakLowestLevel", "StreakHighestLevel", "PerfectGames", "WeeklyCharts",
            "BestWeek", "DailyStep", "MostPlayedChart", "ClosestCall", "BiggestJump", "BiggestDay"
        };
        var official = everywhere
            .Concat(new[] { "RoughGames", "StageBreaks", "CoOpPasses", "FullImports", "RarestPass" }).ToArray();
        return new TheoryData<MixEnum, string[]>
        {
            { MixEnum.Phoenix, official },
            { MixEnum.Phoenix2, official },
            { MixEnum.Rise, everywhere.Concat(new[] { "Misses", "FullCombos" }).ToArray() },
            { MixEnum.RiseArcade, everywhere.Append("Misses").Append("PadAndKeyboard").ToArray() },
            { MixEnum.XX, Array.Empty<string>() }
        };
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-007")]
    [MemberData(nameof(NumbersOfEachMix))]
    public void EachMixHasItsOwnNumbers(MixEnum mix, string[] expected)
    {
        _plays.Add(Play(D22).Scoring(940_000).Judged());
        _plays.Add(Play(D22, 5).Scoring(1_000_000).Judged());
        _records.Add(new RecordedPhoenixScore(D22.Id, 940_000, PhoenixPlate.FairGame, false, Evening));
        var onPad = new[] { new RecordedPhoenixScore(D22.Id, 930_000, PhoenixPlate.FairGame, false, Evening) };

        var numbers = PlayerNumbers.WorkOut(
            new StoredScores(_records, _plays, _earlierJudgedPlays, _passedOutsidePlays),
            new ChallengeEntries(_weekly, _daily), onPad, new MixFacts(mix, new[] { D22 }, _holdTicks, _limboDays));

        Assert.Equal(expected.Order(), numbers.Select(n => n.Kind.ToString()).Order());
    }

    private static double Worth(int score, PhoenixPlate plate = PhoenixPlate.RoughGame, bool isBroken = false)
    {
        return ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false)
            .GetScore(D22.Type, D22.Level, score, plate, isBroken);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    [Trait("Verifies", "BOARDS-016")]
    [Trait("Verifies", "BOARDS-017")]
    public void TheTwoSumsAreNumbersEvenForAPlayerWithNoPlayAndNoRecord()
    {
        var player = Guid.NewGuid();
        var monday = new DateOnly(2026, 12, 14);
        _weekly.Add(new WeekEntry(player, monday, false, D22.Id, 950_000, PhoenixPlate.FairGame, false));
        _weekly.Add(new WeekEntry(player, monday.AddDays(7), true, D22.Id, 990_000, null, false));
        _daily.Add(new DayEntry(player, monday, false, false, D22.Id, 940_000, null, false));
        _daily.Add(new DayEntry(player, monday.AddDays(1), false, false, D22.Id, 880_000, null, true));

        var numbers = WorkOut(MixEnum.Phoenix2, D22).ToDictionary(n => n.Kind);

        Assert.Equal(new PlayerNumber(PlayerNumberKind.WeeklyCharts,
            Worth(990_000) + Worth(950_000, PhoenixPlate.FairGame), 2), numbers[PlayerNumberKind.WeeklyCharts]);
        Assert.Equal(new PlayerNumber(PlayerNumberKind.BestWeek, Worth(990_000)), numbers[PlayerNumberKind.BestWeek]);
        Assert.Equal(new PlayerNumber(PlayerNumberKind.DailyStep, Worth(940_000), 2), numbers[PlayerNumberKind.DailyStep]);
        Assert.Equal(0, numbers[PlayerNumberKind.Plays].Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-007")]
    public void APlayerWithRecordsAndNoPlaysHasEveryNumberAndOneWithNeitherHasNone()
    {
        Assert.Empty(WorkOut(MixEnum.Phoenix2, D22));

        _records.Add(new RecordedPhoenixScore(D22.Id, 1_000_000, PhoenixPlate.PerfectGame, false, Evening));

        var numbers = WorkOut(MixEnum.Phoenix2, D22).ToDictionary(n => n.Kind, n => n.Value);
        Assert.Equal(1, numbers[PlayerNumberKind.PerfectGames]);
        Assert.Equal(0, numbers[PlayerNumberKind.Plays]);
        Assert.Equal(0, numbers[PlayerNumberKind.ArrowsPressed]);
        Assert.DoesNotContain(PlayerNumberKind.StreakLowestLevel, numbers.Keys);
    }
}
