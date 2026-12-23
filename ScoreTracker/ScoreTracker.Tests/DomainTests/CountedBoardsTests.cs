using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class CountedBoardsTests
{
    private static readonly Guid Player = Guid.NewGuid();
    private static readonly DateOnly Monday = new(2026, 12, 14);

    private readonly Dictionary<Guid, Chart> _charts = new();
    private readonly List<WeekEntry> _weekly = new();
    private readonly List<DayEntry> _daily = new();

    private Chart Chart(int level, ChartType type = ChartType.Double)
    {
        var chart = new ChartBuilder().WithType(type).WithLevel(level).Build();
        _charts[chart.Id] = chart;
        return chart;
    }

    private Chart Entered(DateOnly week, int level, int score = 950_000, PhoenixPlate? plate = null,
        bool isBroken = false, ChartType type = ChartType.Double, bool isLive = false)
    {
        var chart = Chart(level, type);
        _weekly.Add(new WeekEntry(Player, week, isLive, chart.Id, score, plate, isBroken));
        return chart;
    }

    private void Played(DateOnly day, int level = 20, bool isLimbo = false, bool isBroken = false, bool isLive = false)
    {
        _daily.Add(new DayEntry(Player, day, isLive, isLimbo, Chart(level).Id, 950_000, null, isBroken));
    }

    private IReadOnlyList<CountedWeek> Weeks(MixEnum mix = MixEnum.Phoenix2)
    {
        return CountedBoards.Weeks(mix, _weekly, _charts);
    }

    private IReadOnlyList<CountedDay> Days(MixEnum mix = MixEnum.Phoenix2)
    {
        return CountedBoards.Days(mix, _daily, _charts);
    }

    private double Worth(Chart chart, int score = 950_000, PhoenixPlate plate = PhoenixPlate.RoughGame,
        MixEnum mix = MixEnum.Phoenix2)
    {
        return ScoringConfiguration.PumbilityScoring(mix, false).GetScore(chart.Type, chart.Level, score, plate);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    public void AFifthChartOnlyCountsWhenItBeatsOneOfTheFour()
    {
        var charts = new[] { 21, 24, 20, 23, 22 }.Select(level => Entered(Monday, level)).ToArray();

        var week = Assert.Single(Weeks());

        Assert.Equal(5, week.Played);
        Assert.Equal(new[] { charts[1].Id, charts[3].Id, charts[4].Id, charts[0].Id }, week.Counted.Select(e => e.ChartId));
        Assert.Equal(Worth(charts[1]) + Worth(charts[3]) + Worth(charts[4]) + Worth(charts[0]), week.Sum, 9);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    public void AQuietWeekIsntMadeUpForByABusyOne()
    {
        for (var level = 16; level < 23; level++) Entered(Monday, level);
        Entered(Monday.AddDays(7), 10, isLive: true);

        Assert.Equal(new[] { (Monday.AddDays(7), true, 1, 1), (Monday, false, 7, 4) },
            Weeks().Select(w => (w.Week, w.IsLive, w.Played, w.Counted.Count)));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    public void ABreakACoOpAndAnEntryWorthNothingWerePlayedAndDontCount()
    {
        Entered(Monday, 22, isBroken: true);
        Entered(Monday, 3, type: ChartType.CoOp);
        Entered(Monday, 9);
        var counted = Entered(Monday, 10);
        Entered(Monday.AddDays(-7), 23, isBroken: true);

        var week = Assert.Single(Weeks());

        Assert.Equal((Monday, 4), (week.Week, week.Played));
        Assert.Equal(counted.Id, Assert.Single(week.Counted).ChartId);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, ChartType.Double)]
    [InlineData(MixEnum.Phoenix2, ChartType.Double)]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble)]
    [InlineData(MixEnum.RiseArcade, ChartType.Double)]
    [Trait("Verifies", "BOARDS-016")]
    public void NoPlateIsARoughGameAndAPlateIsWorthWhatTheMixGivesIt(MixEnum mix, ChartType type)
    {
        var bare = Entered(Monday, 20, type: type);
        var plated = Entered(Monday, 20, plate: PhoenixPlate.UltimateGame, type: type);

        var values = Weeks(mix).Single().Counted.ToDictionary(e => e.ChartId, e => e.Value);

        Assert.True(values[bare.Id] > 0);
        Assert.Equal(Worth(bare, mix: mix), values[bare.Id]);
        Assert.Equal(Worth(plated, plate: PhoenixPlate.UltimateGame, mix: mix), values[plated.Id]);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-017")]
    public void AWeekWithALimboDayAddsUpTheOtherSix()
    {
        for (var i = 0; i < 7; i++) Played(Monday.AddDays(i), isLimbo: i == 4);

        var days = Days();

        Assert.Equal(new[] { 6, 5, 3, 2, 1, 0 }.Select(i => Monday.AddDays(i)), days.Select(d => d.Day));
        Assert.All(days, d => Assert.True(d.Entry.Value > 0));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-017")]
    public void ABreakIsADayWorthNothingAndTodayCounts()
    {
        Played(Monday, isBroken: true);
        Played(Monday.AddDays(1), isLive: true);

        Assert.Equal(new[] { (Monday.AddDays(1), true, false), (Monday, false, true) },
            Days().Select(d => (d.Day, d.IsLive, d.Entry.Value == 0)));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    [Trait("Verifies", "BOARDS-017")]
    public void AnEntryOnAChartTheMixNoLongerHasIsLeftOut()
    {
        Entered(Monday, 22);
        Played(Monday);
        _charts.Clear();

        Assert.Empty(Weeks());
        Assert.Empty(Days());
    }

    [Theory]
    [InlineData("2024-06-17", "2026-07-14", "2026-12-22T19:00:00Z", 132, 139)]
    [InlineData("2026-07-13", "2026-07-24", "2026-12-22T19:00:00Z", 24, 130)]
    [InlineData("2026-11-30", "2026-12-06", "2026-12-22T19:00:00Z", 4, 15)]
    [InlineData("2026-11-30", null, "2026-12-22T19:00:00Z", 4, 1)]
    [InlineData(null, null, "2026-12-22T19:00:00Z", 1, 1)]
    [InlineData("2026-11-30", "2026-12-06", "2026-12-21T04:59:00Z", 3, 13)]
    [InlineData("2026-11-30", "2026-12-06", "2026-12-21T05:00:00Z", 4, 14)]
    [Trait("Verifies", "BOARDS-005")]
    public void TheWeeksAndDaysAMixHasHadAreCountedByTheCalendarWithoutLimboDays(string? week, string? day, string now,
        int weeks, int days)
    {
        DateOnly? On(string? date) => date == null ? null : DateOnly.Parse(date);

        Assert.Equal(new BoardsSoFar(weeks, days),
            CountedBoards.SoFar(new FirstBoards(On(week), On(day)), DateTimeOffset.Parse(now)));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    public void ALimboDayAddsNoDay()
    {
        var limbo = Enumerable.Range(0, 7).Select(i => Monday.AddDays(i)).Single(DailyStepLimboPolicy.IsLimboDay);

        BoardsSoFar At(DateOnly day) => CountedBoards.SoFar(new FirstBoards(null, Monday),
            new DateTimeOffset(day.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));

        Assert.Equal(At(limbo.AddDays(-1)).Days, At(limbo).Days);
        Assert.Equal(At(limbo).Days + 1, At(limbo.AddDays(1)).Days);
    }
}
