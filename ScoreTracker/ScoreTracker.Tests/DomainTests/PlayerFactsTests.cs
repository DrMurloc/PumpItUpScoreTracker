using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlayerFactsTests
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly Chart D22 = Chart(22, ChartType.Double);
    private static readonly Chart S20 = Chart(20);
    private static readonly Chart S18 = Chart(18);

    private readonly List<KeptRow> _history = new();
    private readonly List<RecordedPhoenixScore> _records = new();
    private readonly List<RecordedPhoenixScore> _onPad = new();
    private readonly Dictionary<Guid, int> _publicPasses = new();
    private bool _isPublic = true;

    private static Chart Chart(int level, ChartType type = ChartType.Single)
    {
        return new ChartBuilder().WithType(type).WithLevel(level).WithNoteCount(1000).Build();
    }

    private void Played(Chart chart, int minute, int score = 950_000, bool isBroken = false, bool isBest = false)
    {
        var play = new PlayBuilder().On(chart).At(Evening.AddMinutes(minute)).Judged().Scoring(score);
        _history.Add(new KeptRow((isBroken ? play.Broken() : play).Build() with { IsBest = isBest }));
    }

    private void Typed(Chart chart, int minute, int? score)
    {
        _history.Add(new KeptRow(new PlayBuilder().On(chart).At(Evening.AddMinutes(minute))
            .From(ScoreJournalEntry.ManualSource).Build() with { Score = score, IsBest = true }));
    }

    private void Record(Chart chart, int? score, bool isBroken = false, int day = 0)
    {
        _records.Add(new RecordedPhoenixScore(chart.Id, score, isBroken ? null : PhoenixPlate.FairGame, isBroken,
            Evening.AddDays(day)));
    }

    private void OnPad(Chart chart, int score, bool isBroken = false)
    {
        _onPad.Add(new RecordedPhoenixScore(chart.Id, score, null, isBroken, Evening));
    }

    private PlayerNumber? Fact(PlayerNumberKind kind, MixEnum mix = MixEnum.Phoenix2)
    {
        var charts = new[] { D22, S20, S18 };
        var stored = PlayPolicy.Classify(_records, _history, charts.ToDictionary(c => c.Id), _isPublic);
        return PlayerNumbers.WorkOut(stored, new ChallengeEntries(Array.Empty<WeekEntry>(), Array.Empty<DayEntry>()),
                _onPad, new MixFacts(mix, charts, Array.Empty<HoldTickChartStat>(), Array.Empty<LimboDay>(), _publicPasses))
            .SingleOrDefault(n => n.Kind == kind);
    }

    private void AssertNames(Chart chart, double value, PlayerNumber? fact)
    {
        Assert.Equal((chart.Id, value), (fact?.ChartId, fact?.Value));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void TheMostPlayedChartCountsEveryPlayAndOfTwoAlikeNamesTheOnePlayedLast()
    {
        Played(D22, 0, isBroken: true);
        Played(D22, 5);
        Played(S20, 10);
        AssertNames(D22, 2, Fact(PlayerNumberKind.MostPlayedChart));

        Played(S20, 15, isBroken: true);
        AssertNames(S20, 2, Fact(PlayerNumberKind.MostPlayedChart));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void TheBiggestDayRunsFromFiveUtcAndKeepsItsDateWithHowManyPlays()
    {
        Played(D22, 0);
        Played(S20, 7 * 60);
        Played(S18, 24 * 60);

        var day = Fact(PlayerNumberKind.BiggestDay);

        Assert.Equal(new DateOnly(2026, 12, 4).DayNumber, day!.Value);
        Assert.Equal(2, day.Count);
        Assert.Null(day.ChartId);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void TheClosestCallIsThePassFewestPointsShortOfAGrade()
    {
        Record(D22, 984_698);
        Record(S20, 989_000);
        Record(S18, 984_999, isBroken: true);

        AssertNames(D22, 984_698, Fact(PlayerNumberKind.ClosestCall));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void ARecordAtTheTopGradeHasNoGradeLeftToMiss()
    {
        Record(D22, 999_999);

        Assert.Null(Fact(PlayerNumberKind.ClosestCall));
        AssertNames(D22, 989_999, Rise(989_999));

        PlayerNumber? Rise(int score)
        {
            _records.Clear();
            Record(D22, 990_000);
            Assert.Null(Fact(PlayerNumberKind.ClosestCall, MixEnum.Rise));
            _records.Clear();
            Record(D22, score);
            return Fact(PlayerNumberKind.ClosestCall, MixEnum.Rise);
        }
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void TheRarestPassIsTheChartFewestHaveAndTheHigherLevelOnATie()
    {
        Record(S20, 900_000, day: 1);
        Record(D22, 900_000);
        Record(S18, 990_000, isBroken: true);
        _publicPasses[D22.Id] = 3;
        _publicPasses[S20.Id] = 3;
        AssertNames(D22, 3, Fact(PlayerNumberKind.RarestPass));

        _publicPasses[S20.Id] = 2;
        AssertNames(S20, 2, Fact(PlayerNumberKind.RarestPass));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void APrivatePlayersOwnPassIsCountedInWithThePublicOnes()
    {
        _isPublic = false;
        Record(D22, 900_000);

        AssertNames(D22, 1, Fact(PlayerNumberKind.RarestPass));

        _publicPasses[D22.Id] = 6;
        AssertNames(D22, 7, Fact(PlayerNumberKind.RarestPass));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void PadAndKeyboardIsTheChartFurthestAboveTheirPhoenix2Best()
    {
        Record(D22, 960_000);
        Record(S20, 990_000);
        Record(S18, 999_000);
        OnPad(D22, 930_000);
        OnPad(S20, 975_000);
        AssertNames(D22, 30_000, Fact(PlayerNumberKind.PadAndKeyboard, MixEnum.RiseArcade));
        Assert.Null(Fact(PlayerNumberKind.PadAndKeyboard, MixEnum.Rise));

        _onPad.Clear();
        OnPad(D22, 960_000);
        OnPad(S20, 995_000);
        Assert.Null(Fact(PlayerNumberKind.PadAndKeyboard, MixEnum.RiseArcade));
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-015")]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    public void ABrokenRunIsNeverAboveAPass(bool isKeyboardBroken, bool isPadBroken, bool isAbove)
    {
        Record(D22, 960_000, isKeyboardBroken);
        OnPad(D22, 930_000, isPadBroken);

        Assert.Equal(isAbove, Fact(PlayerNumberKind.PadAndKeyboard, MixEnum.RiseArcade) != null);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void AJumpIsWhatOnePlayAddedToTheBestPassBeforeIt()
    {
        Played(D22, 0, 850_000);
        Played(D22, 5, 890_000);
        Played(D22, 10, 900_000, isBest: true);
        Played(S20, 15, 940_000, isBroken: true);
        Played(S20, 20, 600_000);
        Played(S20, 25, 630_000);

        AssertNames(D22, 40_000, Fact(PlayerNumberKind.BiggestJump));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void AFirstPassAndAPlayThatBeatsNothingAreNoJump()
    {
        Played(D22, 0, 700_000, isBroken: true);
        Played(D22, 5, 950_000);
        Played(D22, 10, 940_000);

        Assert.Null(Fact(PlayerNumberKind.BiggestJump));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void TheBestBeforeAPlayMayBeATypedScoreAnOldOneOrOneWithNoScore()
    {
        Typed(D22, 0, 900_000);
        Played(D22, 5, 960_000, isBest: true);
        AssertNames(D22, 60_000, Fact(PlayerNumberKind.BiggestJump));

        _history.Clear();
        _history.Add(new KeptRow(new PlayBuilder().On(S20).At(Evening).Judged().Scoring(960_000), HasOlderPass: true,
            BestOlderPass: 920_000));
        AssertNames(S20, 40_000, Fact(PlayerNumberKind.BiggestJump));

        _history.Clear();
        Typed(D22, 0, null);
        Played(D22, 5, 960_000, isBest: true);
        Assert.Null(Fact(PlayerNumberKind.BiggestJump));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void ABetterPassWithNoTimeOfItsOwnMayBeOlderThanThePlaysSoOnlyOneThatBecameTheRecordIsAJump()
    {
        Played(D22, 0, 900_000);
        Played(D22, 5, 950_000);
        Typed(D22, 60, 990_000);
        Assert.Null(Fact(PlayerNumberKind.BiggestJump));

        _history.Clear();
        Played(D22, 0, 900_000);
        Played(D22, 5, 950_000, isBest: true);
        Typed(D22, 60, 990_000);
        AssertNames(D22, 50_000, Fact(PlayerNumberKind.BiggestJump));

        _history.Clear();
        Played(D22, 0, 900_000);
        Played(D22, 5, 950_000);
        Typed(D22, 60, 950_000);
        AssertNames(D22, 50_000, Fact(PlayerNumberKind.BiggestJump));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void AFactWithNothingToNameIsntKept()
    {
        Record(D22, 700_000, isBroken: true);

        var facts = new[]
        {
            PlayerNumberKind.MostPlayedChart, PlayerNumberKind.RarestPass, PlayerNumberKind.ClosestCall,
            PlayerNumberKind.BiggestJump, PlayerNumberKind.BiggestDay
        };

        Assert.All(facts, kind => Assert.Null(Fact(kind)));
        Assert.Null(Fact(PlayerNumberKind.PadAndKeyboard, MixEnum.RiseArcade));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public void TheBestPlacementIsCountedForEveryoneWithTheChartsTheyAreFirstOn()
    {
        var player = Guid.NewGuid();

        var (userId, best) = Assert.Single(PlayerNumbers.OfEveryone(Array.Empty<ChartFirsts>(),
            new[] { new ChartPlacement(player, S20.Id, 3, 7) }));

        Assert.Equal(player, userId);
        Assert.Equal(new PlayerNumber(PlayerNumberKind.BestChartPlacement, 3, 7, S20.Id), best);
    }
}
