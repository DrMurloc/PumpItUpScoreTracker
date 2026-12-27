using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Contracts.Messages;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class DailyStepSagaTests
{
    private static readonly DateTimeOffset NormalDay = FindDay(limbo: false);
    private static readonly DateTimeOffset LimboDay = FindDay(limbo: true);

    private static DateTimeOffset FindDay(bool limbo)
    {
        var day = new DateTimeOffset(2026, 6, 1, 5, 0, 0, TimeSpan.Zero);
        for (var i = 0; i < 14; i++, day = day.AddDays(1))
            if (DailyStepLimboPolicy.IsLimboDay(day) == limbo)
                return day;
        throw new InvalidOperationException("No matching day within two weeks");
    }

    [Fact]
    [Trait("Verifies", "DAILY-002")]
    public async Task RotationExitsEarlyWhenTodaysBoardIsStillLive()
    {
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(Guid.NewGuid(), NormalDay, false, NormalDay.AddHours(6)));
        var saga = BuildSaga(daily, now: NormalDay);

        await saga.Consume(Context(new RotateDailyStepCommand()));

        daily.Verify(d => d.ClearBoard(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
        daily.Verify(d => d.RegisterDailyChart(It.IsAny<MixEnum>(), It.IsAny<DailyStepBoard>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-002")]
    public async Task RotationSkipsWhenTheMixHasNoCharts()
    {
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyStepBoard?)null);
        var charts = ChartsReturning(Array.Empty<Chart>());
        var saga = BuildSaga(daily, charts, now: NormalDay);

        await saga.Consume(Context(new RotateDailyStepCommand(MixEnum.Phoenix2)));

        daily.Verify(d => d.ClearBoard(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
        daily.Verify(d => d.RegisterDailyChart(It.IsAny<MixEnum>(), It.IsAny<DailyStepBoard>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-002")]
    [Trait("Verifies", "DAILY-003")]
    public async Task RotationOnANormalDayDrawsAStandardBandSingleOrDouble()
    {
        var s20 = ChartAt(ChartType.Single, 20);
        var d22 = ChartAt(ChartType.Double, 22);
        var easy = ChartAt(ChartType.Single, 10);
        var coop = ChartAt(ChartType.CoOp, 20);
        var daily = FreshBoard();
        var saga = BuildSaga(daily, ChartsReturning(new[] { s20, d22, easy, coop }), now: NormalDay);

        await saga.Consume(Context(new RotateDailyStepCommand()));

        daily.Verify(d => d.RegisterDailyChart(MixEnum.Phoenix,
            It.Is<DailyStepBoard>(b => !b.IsLimbo
                                       && (b.ChartId == s20.Id || b.ChartId == d22.Id)
                                       && b.ExpirationDate == NormalDay.AddDays(1)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-003")]
    public async Task RotationOnALimboDayDrawsAnEasyChartFlaggedLimbo()
    {
        var s20 = ChartAt(ChartType.Single, 20);
        var easy = ChartAt(ChartType.Single, 8);
        var daily = FreshBoard();
        var saga = BuildSaga(daily, ChartsReturning(new[] { s20, easy }), now: LimboDay);

        await saga.Consume(Context(new RotateDailyStepCommand()));

        daily.Verify(d => d.RegisterDailyChart(MixEnum.Phoenix,
            It.Is<DailyStepBoard>(b => b.IsLimbo && b.ChartId == easy.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-002")]
    [Trait("Verifies", "DAILY-011")]
    public async Task RotationSnapshotsTheFinishingBoardThenClears()
    {
        var finishingChart = Guid.NewGuid();
        var entrant = Guid.NewGuid();
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(finishingChart, NormalDay.AddDays(-1), false, NormalDay.AddHours(-1)));
        daily.Setup(d => d.GetEntries(MixEnum.Phoenix, finishingChart, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Entry(finishingChart, 950_000, entrant) });
        var saga = BuildSaga(daily, ChartsReturning(new[] { ChartAt(ChartType.Single, 20) }), now: NormalDay);

        await saga.Consume(Context(new RotateDailyStepCommand()));

        daily.Verify(d => d.WriteHistories(MixEnum.Phoenix,
            It.Is<IEnumerable<DailyStepPlacing>>(ps => ps.Any(p => p.UserId == entrant && p.Place == 1)),
            It.IsAny<CancellationToken>()), Times.Once);
        daily.Verify(d => d.ClearBoard(MixEnum.Phoenix, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-011")]
    public async Task AFinishedDayKeepsHowEachEntryWasRecorded()
    {
        var finishingChart = Guid.NewGuid();
        var typed = Guid.NewGuid();
        var imported = Guid.NewGuid();
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(finishingChart, NormalDay.AddDays(-1), false, NormalDay.AddHours(-1)));
        daily.Setup(d => d.GetEntries(MixEnum.Phoenix, finishingChart, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Entry(finishingChart, 930_000, typed, source: ChallengeEntrySource.Manual),
                Entry(finishingChart, 950_000, imported)
            });
        var kept = Array.Empty<DailyStepPlacing>();
        daily.Setup(d => d.WriteHistories(MixEnum.Phoenix, It.IsAny<IEnumerable<DailyStepPlacing>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<DailyStepPlacing>, CancellationToken>((_, p, _) => kept = p.ToArray())
            .Returns(Task.CompletedTask);
        var saga = BuildSaga(daily, ChartsReturning(new[] { ChartAt(ChartType.Single, 20) }), now: NormalDay);

        await saga.Consume(Context(new RotateDailyStepCommand()));

        Assert.Equal(new[] { (imported, 1, ChallengeEntrySource.Official), (typed, 2, ChallengeEntrySource.Manual) },
            kept.Select(p => (p.UserId, p.Place, p.Source)));
    }

    [Fact]
    [Trait("Verifies", "DAILY-006")]
    public async Task IntakeSavesTheBestScoreForANewEntryOnANormalDay()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var userId = Guid.NewGuid();
        var (daily, saga) = IntakeContext(Board(chart.Id, isLimbo: false), chart, NormalDay);

        await saga.Consume(Context(Observed(userId, chart.Id, best: 950_000, lowestPass: 800_000)));

        daily.Verify(d => d.SaveEntry(MixEnum.Phoenix,
            It.Is<DailyStepEntry>(e => e.UserId == userId && e.Score == (PhoenixScore)950_000
                                       && e.Source == ChallengeEntrySource.Official),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-008")]
    public async Task IntakeKeepsAHigherExistingScoreWhenALowerBestIsObservedOnANormalDay()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var userId = Guid.NewGuid();
        var (daily, saga) = IntakeContext(Board(chart.Id, isLimbo: false), chart, NormalDay,
            existing: new[] { Entry(chart.Id, 980_000, userId) });

        await saga.Consume(Context(Observed(userId, chart.Id, best: 900_000, lowestPass: 850_000)));

        daily.Verify(d => d.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<DailyStepEntry>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-006")]
    [Trait("Verifies", "DAILY-008")]
    public async Task IntakeSavesTheLowestPassingScoreOnALimboDay()
    {
        var chart = ChartAt(ChartType.Single, 10);
        var userId = Guid.NewGuid();
        var (daily, saga) = IntakeContext(Board(chart.Id, isLimbo: true), chart, LimboDay,
            existing: new[] { Entry(chart.Id, 990_000, userId) });

        await saga.Consume(Context(Observed(userId, chart.Id, best: 990_000, lowestPass: 720_000)));

        daily.Verify(d => d.SaveEntry(MixEnum.Phoenix,
            It.Is<DailyStepEntry>(e => e.UserId == userId && e.Score == (PhoenixScore)720_000
                                       && !e.IsBroken && e.Source == ChallengeEntrySource.Official),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-006")]
    public async Task IntakeSkipsOnALimboDayWhenNoRunPassed()
    {
        var chart = ChartAt(ChartType.Single, 10);
        var userId = Guid.NewGuid();
        var (daily, saga) = IntakeContext(Board(chart.Id, isLimbo: true), chart, LimboDay);

        await saga.Consume(Context(Observed(userId, chart.Id, best: 700_000, lowestPass: null,
            bestIsBroken: true)));

        daily.Verify(d => d.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<DailyStepEntry>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-006")]
    public async Task IntakeSkipsWhenTheObservedChartIsNotTodaysBoard()
    {
        var boardChart = ChartAt(ChartType.Single, 20);
        var (daily, saga) = IntakeContext(Board(boardChart.Id, isLimbo: false), boardChart, NormalDay);

        await saga.Consume(Context(Observed(Guid.NewGuid(), Guid.NewGuid(), best: 950_000, lowestPass: 900_000)));

        daily.Verify(d => d.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<DailyStepEntry>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-014")]
    public async Task PlacementQueryRanksTheCallerAndCountsTheBoard()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var me = Guid.NewGuid();
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Board(chart.Id, isLimbo: false));
        daily.Setup(d => d.GetEntries(MixEnum.Phoenix, chart.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Entry(chart.Id, 990_000, Guid.NewGuid()),
                Entry(chart.Id, 950_000, me),
                Entry(chart.Id, 900_000, Guid.NewGuid())
            });
        var saga = BuildSaga(daily, now: NormalDay);

        var placement = await saga.Handle(new GetDailyStepPlacementQuery(me), CancellationToken.None);

        Assert.NotNull(placement);
        Assert.Equal(2, placement!.Place);
        Assert.Equal(3, placement.Total);
        Assert.False(placement.IsLimbo);
    }

    [Fact]
    [Trait("Verifies", "DAILY-007")]
    public async Task ManualRecordSavesTheSubmittedScoreStampedManual()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var me = new UserBuilder().Build();
        var meId = me.Id;
        var (daily, saga) = IntakeContext(Board(chart.Id, isLimbo: false), chart, NormalDay,
            currentUser: CurrentUserReturning(me));

        await saga.Handle(new RecordDailyStepScoreCommand(875_000, PhoenixPlate.MarvelousGame),
            CancellationToken.None);

        daily.Verify(d => d.SaveEntry(MixEnum.Phoenix,
            It.Is<DailyStepEntry>(e => e.UserId == meId && e.Score == (PhoenixScore)875_000
                                       && e.Plate == PhoenixPlate.MarvelousGame && !e.IsBroken
                                       && e.Source == ChallengeEntrySource.Manual),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-008")]
    public async Task ManualLimboLowReplacesAHigherOfficialEntry()
    {
        var chart = ChartAt(ChartType.Single, 10);
        var me = new UserBuilder().Build();
        var meId = me.Id;
        var (daily, saga) = IntakeContext(Board(chart.Id, isLimbo: true), chart, LimboDay,
            existing: new[] { Entry(chart.Id, 970_000, meId) },
            currentUser: CurrentUserReturning(me));

        await saga.Handle(new RecordDailyStepScoreCommand(680_000, PhoenixPlate.FairGame),
            CancellationToken.None);

        daily.Verify(d => d.SaveEntry(MixEnum.Phoenix,
            It.Is<DailyStepEntry>(e => e.UserId == meId && e.Score == (PhoenixScore)680_000
                                       && e.Source == ChallengeEntrySource.Manual),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-003")]
    public async Task RiseDrawsAHalfDoubleWhenItIsTheOnlyChartInTheBand()
    {
        var hd20 = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var s10 = new ChartBuilder().WithType(ChartType.Single).WithLevel(10).WithMix(MixEnum.Rise).Build();
        var daily = FreshBoard();
        var saga = BuildSaga(daily, ChartsReturning(new[] { hd20, s10 }), now: NormalDay);

        await saga.Consume(Context(new RotateDailyStepCommand(MixEnum.Rise)));

        daily.Verify(d => d.RegisterDailyChart(MixEnum.Rise,
            It.Is<DailyStepBoard>(b => !b.IsLimbo && b.ChartId == hd20.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-008")]
    public async Task AHalfDoubleEntryOnRiseCarriesTheDoublesCompetitiveLevel()
    {
        var hd20 = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var me = new UserBuilder().Build();
        var meId = me.Id;
        var (daily, saga) = IntakeContext(Board(hd20.Id, isLimbo: false), hd20, NormalDay,
            currentUser: CurrentUserReturning(me));

        await saga.Handle(new RecordDailyStepScoreCommand(905_000, PhoenixPlate.SuperbGame, MixEnum.Rise),
            CancellationToken.None);

        daily.Verify(d => d.SaveEntry(MixEnum.Rise,
            It.Is<DailyStepEntry>(e => e.UserId == meId && e.CompetitiveLevel == 12.0),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-002")]
    public async Task RisesFirstBoardExpiresAtTheNextReset()
    {
        var s20 = ChartAt(ChartType.Single, 20);
        var s8 = ChartAt(ChartType.Single, 8);
        var daily = FreshBoard();
        var rotation = new DateTimeOffset(2026, 12, 2, 5, 0, 0, TimeSpan.Zero);
        var saga = BuildSaga(daily, ChartsReturning(new[] { s20, s8 }), now: rotation);

        await saga.Consume(Context(new RotateDailyStepCommand(MixEnum.Rise)));

        daily.Verify(d => d.RegisterDailyChart(MixEnum.Rise,
            It.Is<DailyStepBoard>(b => b.ExpirationDate == new DateTimeOffset(2026, 12, 3, 5, 0, 0, TimeSpan.Zero)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-001")]
    public async Task ARecordOnTheRiseArcadeBoardStaysOffPhoenix2sBoardOfTheSameChart()
    {
        var conflict = ChartAt(ChartType.Single, 20);
        var me = new UserBuilder().Build();
        var meId = me.Id;
        var (daily, saga) = IntakeContext(Board(conflict.Id, isLimbo: false), conflict, NormalDay,
            currentUser: CurrentUserReturning(me));

        await saga.Handle(new RecordDailyStepScoreCommand(950_000, PhoenixPlate.SuperbGame, MixEnum.RiseArcade),
            CancellationToken.None);

        daily.Verify(d => d.SaveEntry(MixEnum.RiseArcade, It.Is<DailyStepEntry>(e => e.UserId == meId),
            It.IsAny<CancellationToken>()), Times.Once);
        daily.Verify(d => d.SaveEntry(MixEnum.Phoenix2, It.IsAny<DailyStepEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-004")]
    public async Task TheFourBoardMixesAgreeOnTheWeeksOneLimboDay()
    {
        var mixes = new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade };
        var limboDates = mixes.ToDictionary(m => m, _ => new List<DateTimeOffset>());
        var charts = ChartsReturning(new[] { ChartAt(ChartType.Single, 20), ChartAt(ChartType.Single, 8) });
        var monday = new DateTimeOffset(2026, 11, 23, 5, 0, 0, TimeSpan.Zero);
        for (var i = 0; i < 7; i++)
        {
            var daily = FreshBoard();
            daily.Setup(d => d.RegisterDailyChart(It.IsAny<MixEnum>(), It.IsAny<DailyStepBoard>(),
                    It.IsAny<CancellationToken>()))
                .Callback<MixEnum, DailyStepBoard, CancellationToken>((mix, board, _) =>
                {
                    if (board.IsLimbo) limboDates[mix].Add(board.ForDate);
                })
                .Returns(Task.CompletedTask);
            var saga = BuildSaga(daily, charts, now: monday.AddDays(i));
            foreach (var mix in mixes)
                await saga.Consume(Context(new RotateDailyStepCommand(mix)));
        }

        Assert.All(mixes, m => Assert.Single(limboDates[m]));
        Assert.Single(mixes.Select(m => limboDates[m].Single()).Distinct());
    }

    private static readonly DateTimeOffset RiseReset = new(2026, 12, 9, 5, 0, 0, TimeSpan.Zero);

    private static PostedPlaysRecordedEvent Posted(Guid userId, MixEnum mix, Guid chartId, int score,
        bool isBroken, DateTimeOffset playedAt) =>
        new(userId, mix, new[]
        {
            new PostedPlaysRecordedEvent.PostedPlay(chartId, score, isBroken ? null : PhoenixPlate.SuperbGame,
                isBroken, playedAt)
        });

    private static void VerifyNoEntry(Mock<IDailyStepRepository> daily)
    {
        daily.Verify(d => d.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<DailyStepEntry>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-016")]
    public async Task ATooledPassJustBeforeTheResetEntersTodaysRiseBoard()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var board = new DailyStepBoard(chart.Id, RiseReset.AddDays(-1), false, RiseReset);
        var (daily, saga) = IntakeContext(board, chart, RiseReset.AddMinutes(-10));
        var playerTen = Guid.NewGuid();

        await saga.Consume(Context(Posted(playerTen, MixEnum.Rise, chart.Id, 955_000, false,
            RiseReset.AddMinutes(-12))));

        daily.Verify(d => d.SaveEntry(MixEnum.Rise,
            It.Is<DailyStepEntry>(e => e.UserId == playerTen && e.Score == (PhoenixScore)955_000 && !e.IsBroken
                                       && e.Plate == PhoenixPlate.SuperbGame
                                       && e.Source == ChallengeEntrySource.Tool),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-016")]
    public async Task ATooledPassWithNoPlateEntersTodaysBoard()
    {
        var hd18 = ChartAt(ChartType.HalfDouble, 18);
        var (daily, saga) = IntakeContext(new DailyStepBoard(hd18.Id, RiseReset.AddDays(-1), false, RiseReset), hd18,
            RiseReset.AddHours(-1));
        var playerSixteen = Guid.NewGuid();

        await saga.Consume(Context(new PostedPlaysRecordedEvent(playerSixteen, MixEnum.Rise, new[]
        {
            new PostedPlaysRecordedEvent.PostedPlay(hd18.Id, 978_000, null, false, RiseReset.AddHours(-1))
        })));

        daily.Verify(d => d.SaveEntry(MixEnum.Rise,
            It.Is<DailyStepEntry>(e => e.UserId == playerSixteen && e.Score == (PhoenixScore)978_000 && !e.IsBroken
                                       && e.Plate == null && e.Source == ChallengeEntrySource.Tool),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DAILY-016")]
    public async Task ATooledBreakOnLimboDayLeavesThePassStanding()
    {
        var s8 = ChartAt(ChartType.Single, 8);
        var playerEleven = Guid.NewGuid();
        var (daily, saga) = IntakeContext(new DailyStepBoard(s8.Id, RiseReset.AddDays(-1), true, RiseReset), s8,
            RiseReset.AddHours(-3), existing: new[] { Entry(s8.Id, 640_000, playerEleven) });

        await saga.Consume(Context(Posted(playerEleven, MixEnum.RiseArcade, s8.Id, 520_000, true,
            RiseReset.AddHours(-3))));

        VerifyNoEntry(daily);
    }

    [Fact]
    [Trait("Verifies", "DAILY-016")]
    public async Task ATooledPlayFromTheDayBeforeIsNotEntered()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var expiration = RiseReset.AddDays(1);
        var (daily, saga) = IntakeContext(new DailyStepBoard(chart.Id, RiseReset, false, expiration), chart,
            RiseReset.AddHours(1));

        await saga.Consume(Context(Posted(Guid.NewGuid(), MixEnum.Rise, chart.Id, 950_000, false,
            RiseReset.AddMinutes(-30))));

        VerifyNoEntry(daily);
    }

    [Fact]
    [Trait("Verifies", "DAILY-016")]
    public async Task ATooledPlayOnPhoenix2DoesNotEnterItsBoard()
    {
        var conflict = ChartAt(ChartType.Single, 20);
        var (daily, saga) = IntakeContext(new DailyStepBoard(conflict.Id, RiseReset.AddDays(-1), false, RiseReset),
            conflict, RiseReset.AddHours(-1));

        await saga.Consume(Context(Posted(Guid.NewGuid(), MixEnum.Phoenix2, conflict.Id, 950_000, false,
            RiseReset.AddHours(-1))));

        VerifyNoEntry(daily);
    }

    [Fact]
    [Trait("Verifies", "DAILY-016")]
    [Trait("Verifies", "DAILY-001")]
    public async Task ARiseArcadePlayOnAChartPhoenix2SharesEntersOnlyTheRiseArcadeBoard()
    {
        var conflict = ChartAt(ChartType.Single, 20);
        var (daily, saga) = IntakeContext(new DailyStepBoard(conflict.Id, RiseReset.AddDays(-1), false, RiseReset),
            conflict, RiseReset.AddHours(-1));
        var playerFourteen = Guid.NewGuid();

        await saga.Consume(Context(Posted(playerFourteen, MixEnum.RiseArcade, conflict.Id, 950_000, false,
            RiseReset.AddHours(-1))));

        daily.Verify(d => d.SaveEntry(MixEnum.RiseArcade,
            It.Is<DailyStepEntry>(e => e.UserId == playerFourteen && e.Source == ChallengeEntrySource.Tool),
            It.IsAny<CancellationToken>()), Times.Once);
        daily.Verify(d => d.SaveEntry(MixEnum.Phoenix2, It.IsAny<DailyStepEntry>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DAILY-016")]
    [Trait("Verifies", "DAILY-008")]
    public async Task ATooledBrokenPlayOnANormalDayEntersBrokenWithNoPlate()
    {
        var s20 = ChartAt(ChartType.Single, 20);
        var (daily, saga) = IntakeContext(new DailyStepBoard(s20.Id, RiseReset.AddDays(-1), false, RiseReset), s20,
            RiseReset.AddHours(-2));
        var playerFifteen = Guid.NewGuid();

        await saga.Consume(Context(Posted(playerFifteen, MixEnum.Rise, s20.Id, 870_000, true,
            RiseReset.AddHours(-2))));

        daily.Verify(d => d.SaveEntry(MixEnum.Rise,
            It.Is<DailyStepEntry>(e => e.UserId == playerFifteen && e.Score == (PhoenixScore)870_000 && e.IsBroken
                                       && e.Plate == null && e.Source == ChallengeEntrySource.Tool),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Mock<IDailyStepRepository> FreshBoard()
    {
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyStepBoard?)null);
        return daily;
    }

    private static (Mock<IDailyStepRepository> Daily, DailyStepSaga Saga) IntakeContext(
        DailyStepBoard board, Chart chart, DateTimeOffset now,
        IEnumerable<DailyStepEntry>? existing = null, Mock<ICurrentUserAccessor>? currentUser = null)
    {
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(board);
        daily.Setup(d => d.GetEntries(It.IsAny<MixEnum>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing ?? Array.Empty<DailyStepEntry>());
        var stats = new Mock<IPlayerStatsReader>();
        stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Stats(singles: 18.5, doubles: 12.0));
        return (daily, BuildSaga(daily, ChartsReturning(new[] { chart }), stats, now, currentUser));
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public async Task DailyBoardRanksByScoreAndCarriesSourceBearingEntries()
    {
        var chartId = Guid.NewGuid();
        var me = Guid.NewGuid();
        var rival = Guid.NewGuid();
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Board(chartId, isLimbo: false));
        daily.Setup(d => d.GetEntries(MixEnum.Phoenix, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Entry(chartId, 970_000, me, source: ChallengeEntrySource.Manual),
                Entry(chartId, 990_000, rival)
            });
        var saga = BuildSaga(daily);

        var view = await saga.Handle(new GetDailyStepBoardQuery(MixEnum.Phoenix, me), CancellationToken.None);

        Assert.Equal(new[] { rival, me }, view!.Rows.Select(r => r.Entry.UserId).ToArray());
        Assert.Equal(new[] { 1, 2 }, view.Rows.Select(r => r.Place).ToArray());
        Assert.All(view.Rows, r => Assert.NotNull(r.Player));
        Assert.Equal(2, view.MyRow!.Place);
        Assert.Equal(ChallengeEntrySource.Manual, view.MyRow.Entry.Source);
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public async Task DailyBoardOnLimboRanksAscendingAndDropsBrokenRuns()
    {
        var chartId = Guid.NewGuid();
        var lowest = Guid.NewGuid();
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Board(chartId, isLimbo: true));
        daily.Setup(d => d.GetEntries(MixEnum.Phoenix, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                Entry(chartId, 900_000, Guid.NewGuid()),
                Entry(chartId, 850_000, lowest),
                Entry(chartId, 800_000, Guid.NewGuid(), isBroken: true)
            });
        var saga = BuildSaga(daily);

        var view = await saga.Handle(new GetDailyStepBoardQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(2, view!.Rows.Count);
        Assert.Equal(lowest, view.Rows[0].Entry.UserId);
        Assert.Equal(1, view.Rows[0].Place);
        Assert.Null(view.MyRow);
    }

    [Fact]
    public async Task DailyBoardIsNullBetweenRotations()
    {
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetCurrentChart(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DailyStepBoard?)null);
        var saga = BuildSaga(daily);

        Assert.Null(await saga.Handle(new GetDailyStepBoardQuery(MixEnum.Phoenix), CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-008")]
    public async Task DailyHistoryReadsThePlacingsSnapshot()
    {
        var me = Guid.NewGuid();
        var records = new[]
        {
            new DailyStepHistoryRecord(NormalDay, Guid.NewGuid(), IsLimbo: false, Place: 3, TotalPlayers: 12,
                Score: 950_000, Plate: PhoenixPlate.SuperbGame, IsBroken: false)
        };
        var daily = new Mock<IDailyStepRepository>();
        daily.Setup(d => d.GetUserHistory(MixEnum.Phoenix, me, 14, It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
        var saga = BuildSaga(daily);

        var result = await saga.Handle(new GetUserDailyStepHistoryQuery(me), CancellationToken.None);

        Assert.Equal(records, result);
        daily.Verify(d => d.GetUserHistory(MixEnum.Phoenix, me, 14, It.IsAny<CancellationToken>()), Times.Once);
    }

    private static DailyStepBoard Board(Guid chartId, bool isLimbo) =>
        new(chartId, NormalDay, isLimbo, NormalDay.AddDays(1));

    private static DailyStepScoreObservedEvent Observed(Guid userId, Guid chartId, int best, int? lowestPass,
        bool bestIsBroken = false) =>
        new(userId, MixEnum.Phoenix, chartId, best, PhoenixPlate.SuperbGame.ToString(), bestIsBroken,
            lowestPass, lowestPass == null ? null : PhoenixPlate.SuperbGame.ToString());

    private static Chart ChartAt(ChartType type, int level) =>
        new ChartBuilder().WithType(type).WithLevel(level).WithSongName($"{type}-{level}").Build();

    private static DailyStepEntry Entry(Guid chartId, int score, Guid userId, bool isBroken = false,
        ChallengeEntrySource source = ChallengeEntrySource.Official) =>
        new(userId, chartId, score, PhoenixPlate.SuperbGame, isBroken, 20.0, source);

    private static Mock<IChartRepository> ChartsReturning(IEnumerable<Chart> charts)
    {
        var mock = new Mock<IChartRepository>();
        mock.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        return mock;
    }

    private static PlayerStatsRecord Stats(double singles, double doubles) =>
        new(Guid.NewGuid(), TotalRating: 0, HighestLevel: 1, ClearCount: 0, CoOpRating: 0, CoOpScore: 0,
            SkillRating: 0, SkillScore: 0, SkillLevel: 0, SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0,
            DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0, CompetitiveLevel: (singles + doubles) / 2,
            SinglesCompetitiveLevel: singles, DoublesCompetitiveLevel: doubles);

    private static DailyStepSaga BuildSaga(
        Mock<IDailyStepRepository> daily,
        Mock<IChartRepository>? charts = null,
        Mock<IPlayerStatsReader>? playerStats = null,
        DateTimeOffset? now = null,
        Mock<ICurrentUserAccessor>? currentUser = null,
        Mock<IUserReader>? users = null)
    {
        charts ??= new Mock<IChartRepository>();
        playerStats ??= new Mock<IPlayerStatsReader>();
        currentUser ??= CurrentUserReturning(new UserBuilder().Build());
        users ??= UsersReturning();
        var random = new Mock<IRandomNumberGenerator>();
        random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
        return new DailyStepSaga(daily.Object, charts.Object, playerStats.Object, currentUser.Object,
            FakeDateTime.At(now ?? NormalDay).Object, random.Object, users.Object, new Mock<IBus>().Object,
            NullLogger<DailyStepSaga>.Instance);
    }

    private static Mock<IUserReader> UsersReturning(params User[] known)
    {
        var mock = new Mock<IUserReader>();
        mock.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) =>
                ids.Select(id => known.FirstOrDefault(k => k.Id == id)
                                 ?? new UserBuilder().WithId(id).Build()).ToArray());
        return mock;
    }

    private static Mock<ICurrentUserAccessor> CurrentUserReturning(User user)
    {
        var mock = new Mock<ICurrentUserAccessor>();
        mock.Setup(c => c.User).Returns(user);
        mock.Setup(c => c.IsLoggedIn).Returns(true);
        return mock;
    }

    private static ConsumeContext<T> Context<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }
}
