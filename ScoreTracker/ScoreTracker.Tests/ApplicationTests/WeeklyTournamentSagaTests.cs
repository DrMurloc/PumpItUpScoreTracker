using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Contracts.Messages;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Application;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Handlers;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class WeeklyTournamentSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    public async Task UpdateWeeklyChartsExitsEarlyWhenAnyCurrentWeekIsStillActive()
    {
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new WeeklyTournamentChart(Guid.NewGuid(), Now.AddDays(2))
            });
        var saga = BuildSaga(weeklyTournies: weeklyTournies);

        await saga.Consume(BuildContext(new RotateWeeklyChartsCommand()));

        weeklyTournies.Verify(w => w.ClearTheBoard(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
        weeklyTournies.Verify(w => w.RegisterWeeklyChart(It.IsAny<MixEnum>(), It.IsAny<WeeklyTournamentChart>(),
            It.IsAny<CancellationToken>()), Times.Never);
        weeklyTournies.Verify(w => w.WriteHistories(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<UserTourneyHistory>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    public async Task UpdateWeeklyChartsSkipsRotationEntirelyWhenTheMixHasNoCharts()
    {
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyTournamentChart>());
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        var saga = BuildSaga(charts: charts, weeklyTournies: weeklyTournies);

        await saga.Consume(BuildContext(new RotateWeeklyChartsCommand(MixEnum.Phoenix2)));

        weeklyTournies.Verify(w => w.ClearTheBoard(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
        weeklyTournies.Verify(w => w.RegisterWeeklyChart(It.IsAny<MixEnum>(), It.IsAny<WeeklyTournamentChart>(),
            It.IsAny<CancellationToken>()), Times.Never);
        weeklyTournies.Verify(w => w.WriteHistories(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<UserTourneyHistory>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task UpdateWeeklyChartsWritesHistoriesAndClearsBoardWhenWeekExpired()
    {
        var ctx = ExpiredWeekContext();
        var entryUser = Guid.NewGuid();
        var entryChart = Guid.NewGuid();
        ctx.WeeklyTournies.Setup(w => w.GetEntriesWithSources(MixEnum.Phoenix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (new WeeklyTournamentEntry(entryUser, entryChart, 950000, PhoenixPlate.SuperbGame,
                    IsBroken: false, PhotoUrl: null, CompetitiveLevel: 20), ChallengeEntrySource.Official)
            });

        await ctx.Saga.Consume(BuildContext(new RotateWeeklyChartsCommand()));

        ctx.WeeklyTournies.Verify(w => w.WriteHistories(MixEnum.Phoenix,
            It.Is<IEnumerable<UserTourneyHistory>>(hs => hs.Any(h => h.UserId == entryUser
                                                                    && h.ChartId == entryChart)),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.ClearTheBoard(MixEnum.Phoenix, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task AFinishedWeekKeepsHowEachEntryWasRecorded()
    {
        var ctx = ExpiredWeekContext();
        var chartId = Guid.NewGuid();
        var typed = Guid.NewGuid();
        var imported = Guid.NewGuid();
        ctx.WeeklyTournies.Setup(w => w.GetEntriesWithSources(MixEnum.Phoenix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (Entry(chartId, 960_000, typed), ChallengeEntrySource.Manual),
                (Entry(chartId, 985_000, imported), ChallengeEntrySource.Official)
            });
        var kept = Array.Empty<UserTourneyHistory>();
        ctx.WeeklyTournies.Setup(w => w.WriteHistories(MixEnum.Phoenix, It.IsAny<IEnumerable<UserTourneyHistory>>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, IEnumerable<UserTourneyHistory>, CancellationToken>((_, h, _) => kept = h.ToArray())
            .Returns(Task.CompletedTask);

        await ctx.Saga.Consume(BuildContext(new RotateWeeklyChartsCommand()));

        Assert.Equal(new[] { (imported, 1, ChallengeEntrySource.Official), (typed, 2, ChallengeEntrySource.Manual) },
            kept.Select(h => (h.UserId, h.Place, h.Source)));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    [Trait("Verifies", "WEEKLY-003")]
    public async Task UpdateWeeklyChartsRegistersExactlyOneChartPerMergedBucket()
    {
        var ctx = ExpiredWeekContext();
        var nextMondayReset = new DateTimeOffset(2026, 5, 4, 5, 0, 0, TimeSpan.Zero);

        await ctx.Saga.Consume(BuildContext(new RotateWeeklyChartsCommand()));

        ctx.WeeklyTournies.Verify(w => w.RegisterWeeklyChart(MixEnum.Phoenix,
            It.Is<WeeklyTournamentChart>(c => c.ExpirationDate == nextMondayReset),
            It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-003")]
    public async Task UpdateWeeklyChartsExcludesAlreadyPlayedChartsWhenPicking()
    {
        var ctx = ExpiredWeekContext();
        var unplayed = ctx.Charts["coop3"];
        var played = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).WithSongName("played").Build();
        ctx.GivenChartList(ReplaceCoOp3WithBoth(ctx.Charts, played));
        ctx.WeeklyTournies.Setup(w => w.GetAlreadyPlayedCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { played.Id });

        await ctx.Saga.Consume(BuildContext(new RotateWeeklyChartsCommand()));

        ctx.WeeklyTournies.Verify(w => w.RegisterWeeklyChart(MixEnum.Phoenix,
            It.Is<WeeklyTournamentChart>(c => c.ChartId == unplayed.Id),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.RegisterWeeklyChart(It.IsAny<MixEnum>(),
            It.Is<WeeklyTournamentChart>(c => c.ChartId == played.Id),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-003")]
    public async Task UpdateWeeklyChartsResetsAlreadyPlayedListWhenAllChartsInBucketAreExhausted()
    {
        var ctx = ExpiredWeekContext();
        var coop3 = ctx.Charts["coop3"];
        var coop4 = ctx.Charts["coop4"];
        var coop5 = ctx.Charts["coop5"];
        ctx.WeeklyTournies.Setup(w => w.GetAlreadyPlayedCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { coop3.Id, coop4.Id, coop5.Id });

        await ctx.Saga.Consume(BuildContext(new RotateWeeklyChartsCommand()));

        ctx.WeeklyTournies.Verify(w => w.ClearAlreadyPlayedCharts(MixEnum.Phoenix,
            It.Is<IEnumerable<Guid>>(ids => ids.Contains(coop3.Id) && ids.Contains(coop4.Id)
                                             && ids.Contains(coop5.Id)),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.RegisterWeeklyChart(MixEnum.Phoenix,
            It.Is<WeeklyTournamentChart>(c => c.ChartId == coop3.Id || c.ChartId == coop4.Id
                                              || c.ChartId == coop5.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-003")]
    public async Task UpdateWeeklyChartsMergesCoOpFourAndFiveIntoCoOpThreeBucket()
    {
        var ctx = ExpiredWeekContext();
        var coop4 = ctx.Charts["coop4"];
        ctx.WeeklyTournies.Setup(w => w.GetAlreadyPlayedCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ctx.Charts["coop3"].Id, ctx.Charts["coop5"].Id });

        await ctx.Saga.Consume(BuildContext(new RotateWeeklyChartsCommand()));

        ctx.WeeklyTournies.Verify(w => w.RegisterWeeklyChart(MixEnum.Phoenix,
            It.Is<WeeklyTournamentChart>(c => c.ChartId == coop4.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-007")]
    public async Task RegisterWeeklyChartScoreSkipsWhenChartNotInCurrentWeek()
    {
        var someOtherChartId = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(someOtherChartId, Now.AddDays(2)) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies);

        var requestedChartId = Guid.NewGuid();
        await saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(requestedChartId, score: 950000)),
            CancellationToken.None);

        weeklyTournies.Verify(w => w.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<WeeklyTournamentEntry>(),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task RegisterWeeklyChartScoreSavesEntryWithComputedCompetitiveLevelWhenNew()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 18.5, doublesCompetitive: 12.0);
        ctx.GivenNoExistingEntries(chart.Id);

        var userId = Guid.NewGuid();
        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 950000, userId: userId)),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == userId && e.Score == (PhoenixScore)950000
                                              && e.CompetitiveLevel == 18.5),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(19.2, true)]
    [InlineData(18.5, false)]
    public async Task RegisterWeeklyChartScoreStampsTheBandVerdictOnTheEntry(
        double singlesCompetitive, bool expectedInRange)
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: singlesCompetitive, doublesCompetitive: 12.0);
        ctx.GivenNoExistingEntries(chart.Id);

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 950000)),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.IsAny<WeeklyTournamentEntry>(), It.IsAny<ChallengeEntrySource>(),
            expectedInRange, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task RegisterWeeklyChartScoreKeepsHigherExistingScoreWhenLowerSubmitted()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenExistingEntries(chart.Id, new[]
        {
            Entry(chart.Id, score: 950000, userId: userId)
        });

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 800000, userId: userId)),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == userId && e.Score == (PhoenixScore)950000),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task RegisterWeeklyChartScoreReplacesScoreWhenHigherSubmitted()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenExistingEntries(chart.Id, new[]
        {
            Entry(chart.Id, score: 800000, userId: userId)
        });

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 990000, userId: userId)),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == userId && e.Score == (PhoenixScore)990000),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task RegisterWeeklyChartScoreClearsBrokenWhenSubmissionIsUnbroken()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenExistingEntries(chart.Id, new[]
        {
            Entry(chart.Id, score: 950000, userId: userId, isBroken: true)
        });

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 950000, userId: userId, isBroken: false)),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == userId && !e.IsBroken),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-019")]
    public async Task RegisterWeeklyChartScorePublishesEventWhenPlaceChanges()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenNoExistingEntries(chart.Id);
        ctx.Users.Setup(u => u.GetUser(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserBuilder().WithId(userId).Build());

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 950000, userId: userId)),
            CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(
            It.Is<UserWeeklyChartsProgressedEvent>(e => e.UserId == userId && e.ChartId == chart.Id
                                                       && e.Score == 950000 && e.Place == 1
                                                       && e.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-019")]
    public async Task RegisterWeeklyChartScoreDoesNotPublishWhenPlaceUnchanged()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenExistingEntries(chart.Id, new[]
        {
            Entry(chart.Id, score: 900000, userId: userId)
        });

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 950000, userId: userId)),
            CancellationToken.None);

        ctx.Bus.Verify(b => b.Publish(It.IsAny<UserWeeklyChartsProgressedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-006")]
    public async Task ScoreImportRegistersOnlyScoresOnTheCurrentWeeklyBoard()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var offBoardChartId = Guid.NewGuid();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 18.5, doublesCompetitive: 12.0);
        ctx.GivenNoExistingEntries(chart.Id);
        var userId = Guid.NewGuid();

        await ctx.Saga.Consume(BuildContext(ScoreImportCompletedEvent.Create(
            new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero),
            ScoreImportCompletedEvent.OfficialImportSource, userId, MixEnum.Phoenix,
            new[]
            {
                new ScoreImportCompletedEvent.ImportedScore(chart.Id, 950000, "SuperbGame", false),
                new ScoreImportCompletedEvent.ImportedScore(offBoardChartId, 999000, "PerfectGame", false)
            })));

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == userId && e.ChartId == chart.Id
                                              && e.Score == (PhoenixScore)950000),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.SaveEntry(It.IsAny<MixEnum>(),
            It.Is<WeeklyTournamentEntry>(e => e.ChartId == offBoardChartId),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-001")]
    [Trait("Verifies", "WEEKLY-006")]
    public async Task ScoreImportRegistersEntriesOntoTheImportingMixesBoard()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext(chart, MixEnum.Phoenix2);
        ctx.GivenStats(singlesCompetitive: 18.5, doublesCompetitive: 12.0);
        ctx.GivenNoExistingEntries(chart.Id);
        var userId = Guid.NewGuid();

        await ctx.Saga.Consume(BuildContext(ScoreImportCompletedEvent.Create(
            new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero),
            ScoreImportCompletedEvent.OfficialImportSource, userId, MixEnum.Phoenix2,
            new[]
            {
                new ScoreImportCompletedEvent.ImportedScore(chart.Id, 950000, "SuperbGame", false)
            })));

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix2,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == userId && e.ChartId == chart.Id
                                              && e.Score == (PhoenixScore)950000),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix, It.IsAny<WeeklyTournamentEntry>(),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PlacementsQueryAnswersOnlyForChartsOnTheBoardWithAnEntry()
    {
        var weeklyChart = new ChartBuilder().WithType(ChartType.Double).WithLevel(21).Build();
        var offBoardChart = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(weeklyChart);
        ctx.GivenExistingEntries(weeklyChart.Id, new[] { Entry(weeklyChart.Id, 970000, userId) });

        var placements = (await ctx.Saga.Handle(
            new GetUserWeeklyPlacementsQuery(userId, MixEnum.Phoenix, new[] { weeklyChart.Id, offBoardChart }),
            CancellationToken.None)).ToArray();

        var placement = Assert.Single(placements);
        Assert.Equal(weeklyChart.Id, placement.ChartId);
        Assert.Equal(1, placement.Place);
    }

    [Fact]
    public async Task PlacementsQueryReturnsNothingForPlayersOffTheBoard()
    {
        var weeklyChart = new ChartBuilder().WithType(ChartType.Double).WithLevel(21).Build();
        var ctx = new HandlerContext(weeklyChart);
        ctx.GivenExistingEntries(weeklyChart.Id, new[] { Entry(weeklyChart.Id, 990000) });

        var placements = await ctx.Saga.Handle(
            new GetUserWeeklyPlacementsQuery(Guid.NewGuid(), MixEnum.Phoenix, new[] { weeklyChart.Id }),
            CancellationToken.None);

        Assert.Empty(placements);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-003")]
    public async Task RisesTopHalfDoublesShareTheDoubles27Bucket()
    {
        var hd27 = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(27).WithMix(MixEnum.Rise).Build();
        var hd28 = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(28).WithMix(MixEnum.Rise).Build();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Rise, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyTournamentChart>());
        weeklyTournies.Setup(w => w.GetEntriesWithSources(MixEnum.Rise, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(WeeklyTournamentEntry, ChallengeEntrySource)>());
        weeklyTournies.Setup(w => w.GetAlreadyPlayedCharts(MixEnum.Rise, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        var saga = BuildSaga(charts: ChartsReturning(new[] { hd27, hd28 }), weeklyTournies: weeklyTournies);

        await saga.Consume(BuildContext(new RotateWeeklyChartsCommand(MixEnum.Rise)));

        weeklyTournies.Verify(w => w.RegisterWeeklyChart(It.IsAny<MixEnum>(), It.IsAny<WeeklyTournamentChart>(),
            It.IsAny<CancellationToken>()), Times.Once);
        weeklyTournies.Verify(w => w.RegisterWeeklyChart(MixEnum.Rise,
            It.Is<WeeklyTournamentChart>(c => c.ChartId == hd27.Id || c.ChartId == hd28.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task AHalfDoubleOnRiseCarriesTheDoublesCompetitiveLevel()
    {
        var chart = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(19).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext(chart, MixEnum.Rise);
        ctx.GivenStats(singlesCompetitive: 21.4, doublesCompetitive: 18.2);
        ctx.GivenNoExistingEntries(chart.Id);
        var userId = Guid.NewGuid();

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, score: 950000, userId: userId), MixEnum.Rise),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Rise,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == userId && e.CompetitiveLevel == 18.2),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task ARisePassWithNoPlateTakesThePlateOfALaterPlatedPass()
    {
        var hd21 = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(21).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext(hd21, MixEnum.Rise);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 21);
        var playerTwo = Guid.NewGuid();
        ctx.GivenExistingEntries(hd21.Id, new[]
        {
            new WeeklyTournamentEntry(playerTwo, hd21.Id, 905000, null, false, null, 21.0)
        }, ChallengeEntrySource.Manual);

        await ctx.Saga.Handle(new RegisterWeeklyChartScoreCommand(
                new WeeklyTournamentEntry(playerTwo, hd21.Id, 900000, PhoenixPlate.UltimateGame, false, null, 21.0),
                MixEnum.Rise, ChallengeEntrySource.Tool),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Rise,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerTwo && e.Score == (PhoenixScore)905000
                                              && !e.IsBroken && e.Plate == PhoenixPlate.UltimateGame),
            ChallengeEntrySource.Manual, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task ABrokenSubmissionLeavesAPassWithNoPlateWithoutOne()
    {
        var s20 = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext(s20, MixEnum.Rise);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 21);
        var playerTwo = Guid.NewGuid();
        ctx.GivenExistingEntries(s20.Id, new[]
        {
            new WeeklyTournamentEntry(playerTwo, s20.Id, 905000, null, false, null, 20.0)
        }, ChallengeEntrySource.Manual);

        await ctx.Saga.Handle(new RegisterWeeklyChartScoreCommand(
                new WeeklyTournamentEntry(playerTwo, s20.Id, 880000, PhoenixPlate.RoughGame, true, null, 20.0),
                MixEnum.Rise),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Rise,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerTwo && !e.IsBroken && e.Plate == null),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    public async Task RisesFirstBoardRunsAShortWeekToTheNextMonday()
    {
        var s20 = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Rise, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyTournamentChart>());
        weeklyTournies.Setup(w => w.GetEntriesWithSources(MixEnum.Rise, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(WeeklyTournamentEntry, ChallengeEntrySource)>());
        weeklyTournies.Setup(w => w.GetAlreadyPlayedCharts(MixEnum.Rise, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        var saga = BuildSaga(charts: ChartsReturning(new[] { s20 }), weeklyTournies: weeklyTournies,
            dateTime: FakeDateTime.At(new DateTimeOffset(2026, 12, 2, 5, 0, 0, TimeSpan.Zero)));

        await saga.Consume(BuildContext(new RotateWeeklyChartsCommand(MixEnum.Rise)));

        weeklyTournies.Verify(w => w.RegisterWeeklyChart(MixEnum.Rise,
            It.Is<WeeklyTournamentChart>(c => c.ChartId == s20.Id
                                              && c.ExpirationDate == new DateTimeOffset(2026, 12, 7, 5, 0, 0,
                                                  TimeSpan.Zero)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-001")]
    public async Task ARecordOnTheRiseArcadeBoardStaysOffPhoenix2sBoardOfTheSameChart()
    {
        var conflict = new ChartBuilder().WithSongName("Conflict").WithType(ChartType.Single).WithLevel(20)
            .WithMix(MixEnum.RiseArcade).Build();
        var ctx = new HandlerContext(conflict, MixEnum.RiseArcade);
        ctx.WeeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(conflict.Id, Now.AddDays(2)) });
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 18);
        ctx.GivenNoExistingEntries(conflict.Id);
        var playerOne = Guid.NewGuid();

        await ctx.Saga.Handle(new RegisterWeeklyChartScoreCommand(
            Entry(conflict.Id, score: 950000, userId: playerOne), MixEnum.RiseArcade), CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.RiseArcade,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerOne && e.ChartId == conflict.Id),
            ChallengeEntrySource.Manual, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix2, It.IsAny<WeeklyTournamentEntry>(),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static readonly DateTimeOffset RiseWeekEnd = new(2026, 12, 14, 5, 0, 0, TimeSpan.Zero);

    private static PostedPlaysRecordedEvent Posted(Guid userId, MixEnum mix,
        params PostedPlaysRecordedEvent.PostedPlay[] plays) => new(userId, mix, plays);

    private static void VerifyNoEntry(HandlerContext ctx)
    {
        ctx.WeeklyTournies.Verify(w => w.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<WeeklyTournamentEntry>(),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-025")]
    public async Task ATooledPlayFromLateSundayNightEntersTheRiseBoardBeforeTheRotation()
    {
        var s20 = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext(s20, MixEnum.Rise, RiseWeekEnd);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 18);
        ctx.GivenNoExistingEntries(s20.Id);
        var playerFive = Guid.NewGuid();

        await ctx.Saga.Consume(BuildContext(Posted(playerFive, MixEnum.Rise,
            new PostedPlaysRecordedEvent.PostedPlay(s20.Id, 951_000, PhoenixPlate.SuperbGame, false,
                RiseWeekEnd.AddMinutes(-52)),
            new PostedPlaysRecordedEvent.PostedPlay(Guid.NewGuid(), 990_000, PhoenixPlate.PerfectGame, false,
                RiseWeekEnd.AddMinutes(-50)))));

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Rise,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerFive && e.ChartId == s20.Id
                                              && e.Score == (PhoenixScore)951_000 && !e.IsBroken
                                              && e.Plate == PhoenixPlate.SuperbGame && e.PhotoUrl == null),
            ChallengeEntrySource.Tool, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.SaveEntry(It.IsAny<MixEnum>(),
            It.Is<WeeklyTournamentEntry>(e => e.ChartId != s20.Id), It.IsAny<ChallengeEntrySource>(),
            It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-025")]
    public async Task ATooledPassWithNoPlateEntersTheBoard()
    {
        var hd21 = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(21).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext(hd21, MixEnum.Rise, RiseWeekEnd);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenNoExistingEntries(hd21.Id);
        var playerSix = Guid.NewGuid();

        await ctx.Saga.Consume(BuildContext(Posted(playerSix, MixEnum.Rise,
            new PostedPlaysRecordedEvent.PostedPlay(hd21.Id, 978_000, null, false, RiseWeekEnd.AddDays(-1)))));

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Rise,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerSix && e.Score == (PhoenixScore)978_000
                                              && !e.IsBroken && e.Plate == null),
            ChallengeEntrySource.Tool, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-025")]
    public async Task ATooledPlayFromBeforeTheBoardsWeekIsNotEntered()
    {
        var d22 = new ChartBuilder().WithType(ChartType.Double).WithLevel(22).WithMix(MixEnum.RiseArcade).Build();
        var expiration = new DateTimeOffset(2026, 12, 21, 5, 0, 0, TimeSpan.Zero);
        var ctx = new HandlerContext(d22, MixEnum.RiseArcade, expiration);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 18);
        ctx.GivenNoExistingEntries(d22.Id);

        await ctx.Saga.Consume(BuildContext(Posted(Guid.NewGuid(), MixEnum.RiseArcade,
            new PostedPlaysRecordedEvent.PostedPlay(d22.Id, 940_000, PhoenixPlate.SuperbGame, false,
                new DateTimeOffset(2026, 12, 14, 3, 0, 0, TimeSpan.Zero)))));

        VerifyNoEntry(ctx);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-025")]
    public async Task ATooledPlayOnPhoenix2DoesNotEnterItsBoard()
    {
        var conflict = new ChartBuilder().WithSongName("Conflict").WithType(ChartType.Single).WithLevel(20)
            .WithMix(MixEnum.Phoenix2).Build();
        var ctx = new HandlerContext(conflict, MixEnum.Phoenix2, RiseWeekEnd);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 18);
        ctx.GivenNoExistingEntries(conflict.Id);

        await ctx.Saga.Consume(BuildContext(Posted(Guid.NewGuid(), MixEnum.Phoenix2,
            new PostedPlaysRecordedEvent.PostedPlay(conflict.Id, 950_000, PhoenixPlate.SuperbGame, false,
                RiseWeekEnd.AddDays(-1)))));

        VerifyNoEntry(ctx);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-025")]
    [Trait("Verifies", "WEEKLY-001")]
    public async Task ARiseArcadePlayOnAChartPhoenix2SharesEntersOnlyTheRiseArcadeBoard()
    {
        var conflict = new ChartBuilder().WithSongName("Conflict").WithType(ChartType.Single).WithLevel(20)
            .WithMix(MixEnum.RiseArcade).Build();
        var ctx = new HandlerContext(conflict, MixEnum.RiseArcade, RiseWeekEnd);
        ctx.WeeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(conflict.Id, RiseWeekEnd) });
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 18);
        ctx.GivenNoExistingEntries(conflict.Id);
        var playerNine = Guid.NewGuid();

        await ctx.Saga.Consume(BuildContext(Posted(playerNine, MixEnum.RiseArcade,
            new PostedPlaysRecordedEvent.PostedPlay(conflict.Id, 950_000, PhoenixPlate.SuperbGame, false,
                RiseWeekEnd.AddDays(-1)))));

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.RiseArcade,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerNine && e.ChartId == conflict.Id),
            ChallengeEntrySource.Tool, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix2, It.IsAny<WeeklyTournamentEntry>(),
            It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-025")]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task ATooledBrokenPlayEntersBrokenWithNoPlate()
    {
        var s20 = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext(s20, MixEnum.Rise, RiseWeekEnd);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 18);
        ctx.GivenNoExistingEntries(s20.Id);
        var playerTen = Guid.NewGuid();

        await ctx.Saga.Consume(BuildContext(Posted(playerTen, MixEnum.Rise,
            new PostedPlaysRecordedEvent.PostedPlay(s20.Id, 870_000, null, true, RiseWeekEnd.AddDays(-2)))));

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Rise,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerTen && e.Score == (PhoenixScore)870_000
                                              && e.IsBroken && e.Plate == null),
            ChallengeEntrySource.Tool, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static readonly DateTimeOffset Tuesday = new(2026, 11, 24, 18, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Thursday = new(2026, 11, 26, 20, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NovemberWeekEnd = new(2026, 11, 30, 5, 0, 0, TimeSpan.Zero);

    [Theory]
    [Trait("Verifies", "WEEKLY-026")]
    [InlineData(ChallengeEntrySource.Manual)]
    [InlineData(ChallengeEntrySource.Official)]
    [InlineData(ChallengeEntrySource.Tool)]
    public async Task AFirstEntryKeepsWhenItCameInAndNoScoreBefore(ChallengeEntrySource source)
    {
        var mix = source == ChallengeEntrySource.Tool ? MixEnum.Rise : MixEnum.Phoenix2;
        var s21 = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).WithMix(mix).Build();
        var ctx = new HandlerContext(s21, mix, NovemberWeekEnd, Thursday);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 18);
        ctx.GivenExistingEntries(s21.Id, new[] { Entry(s21.Id, 981_004) with { ScoreSetAt = Tuesday } });
        var playerOne = Guid.NewGuid();

        await (source switch
        {
            ChallengeEntrySource.Manual => ctx.Saga.Handle(
                new RegisterWeeklyChartScoreCommand(Entry(s21.Id, 963_846, playerOne), mix), CancellationToken.None),
            ChallengeEntrySource.Official => ctx.Saga.Consume(BuildContext(ScoreImportCompletedEvent.Create(
                Thursday.AddMinutes(-1), ScoreImportCompletedEvent.OfficialImportSource, playerOne, mix,
                new[] { new ScoreImportCompletedEvent.ImportedScore(s21.Id, 963_846, "FairGame", false) }))),
            _ => ctx.Saga.Consume(BuildContext(Posted(playerOne, mix,
                new PostedPlaysRecordedEvent.PostedPlay(s21.Id, 963_846, PhoenixPlate.FairGame, false,
                    Tuesday.AddHours(-3)))))
        });

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(mix,
            It.Is<WeeklyTournamentEntry>(e => e.UserId == playerOne && e.ScoreSetAt == Thursday
                                              && e.ScoreBefore == null),
            source, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-026")]
    [InlineData(963_846, false, 971_200, false)]
    [InlineData(963_846, true, 971_200, false)]
    [InlineData(963_846, false, 971_200, true)]
    public async Task AHigherScoreTakesItsOwnMomentAndKeepsTheScoreItReplaced(int score, bool isBroken,
        int newScore, bool newIsBroken)
    {
        var saved = await Resubmitted(
            new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), score, isBroken ? null : PhoenixPlate.FairGame,
                isBroken, null, 20, Tuesday, 940_112),
            newScore, newIsBroken ? null : PhoenixPlate.TalentedGame, newIsBroken);

        Assert.Equal(newScore, (int)saved.Score);
        Assert.Equal(Thursday, saved.ScoreSetAt);
        Assert.Equal((PhoenixScore?)score, saved.ScoreBefore);
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-026")]
    [InlineData(false, 931_507, PhoenixPlate.FairGame, false)]
    [InlineData(false, 950_000, PhoenixPlate.FairGame, false)]
    [InlineData(false, 950_000, PhoenixPlate.TalentedGame, false)]
    [InlineData(false, 931_507, PhoenixPlate.TalentedGame, false)]
    [InlineData(true, 950_000, PhoenixPlate.FairGame, false)]
    [InlineData(true, 931_507, PhoenixPlate.FairGame, false)]
    [InlineData(false, 931_507, null, true)]
    public async Task WithoutAHigherScoreTheMomentAndTheScoreBeforeStay(bool isBroken, int newScore,
        PhoenixPlate? newPlate, bool newIsBroken)
    {
        var saved = await Resubmitted(
            new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), 950_000, isBroken ? null : PhoenixPlate.FairGame,
                isBroken, null, 20, Tuesday, 940_112),
            newScore, newPlate, newIsBroken);

        Assert.Equal(950_000, (int)saved.Score);
        Assert.Equal(newIsBroken ? PhoenixPlate.FairGame : newPlate, saved.Plate);
        Assert.False(saved.IsBroken);
        Assert.Equal(Tuesday, saved.ScoreSetAt);
        Assert.Equal((PhoenixScore?)940_112, saved.ScoreBefore);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-026")]
    public async Task AnEntryWithoutATimeGetsOneOnlyFromAHigherScore()
    {
        var untimed = new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), 950_000, PhoenixPlate.FairGame,
            false, null, 20);

        var platedOnly = await Resubmitted(untimed, 950_000, PhoenixPlate.TalentedGame, false);
        var raised = await Resubmitted(untimed, 958_330, PhoenixPlate.FairGame, false);

        Assert.Null(platedOnly.ScoreSetAt);
        Assert.Null(platedOnly.ScoreBefore);
        Assert.Equal(Thursday, raised.ScoreSetAt);
        Assert.Equal((PhoenixScore?)950_000, raised.ScoreBefore);
    }

    private static async Task<WeeklyTournamentEntry> Resubmitted(WeeklyTournamentEntry existing, int score,
        PhoenixPlate? plate, bool isBroken)
    {
        var d20 = new ChartBuilder().WithId(existing.ChartId).WithType(ChartType.Double).WithLevel(20)
            .WithMix(MixEnum.Phoenix2).Build();
        var ctx = new HandlerContext(d20, MixEnum.Phoenix2, NovemberWeekEnd, Thursday);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenExistingEntries(d20.Id, new[] { existing });
        WeeklyTournamentEntry? saved = null;
        ctx.WeeklyTournies.Setup(w => w.SaveEntry(MixEnum.Phoenix2, It.IsAny<WeeklyTournamentEntry>(),
                It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback((MixEnum _, WeeklyTournamentEntry entry, ChallengeEntrySource _, bool _, CancellationToken _) =>
                saved = entry)
            .Returns(Task.CompletedTask);

        await ctx.Saga.Consume(BuildContext(ScoreImportCompletedEvent.Create(Thursday,
            ScoreImportCompletedEvent.OfficialImportSource, existing.UserId, MixEnum.Phoenix2,
            new[]
            {
                new ScoreImportCompletedEvent.ImportedScore(d20.Id, score, plate?.ToString() ?? "", isBroken)
            })));

        Assert.NotNull(saved);
        return saved;
    }

    private sealed class HandlerContext
    {
        private readonly MixEnum _mix;
        public Mock<IChartRepository> Charts { get; } = new();
        public Mock<IWeeklyTournamentRepository> WeeklyTournies { get; } = new();
        public Mock<IPlayerStatsReader> PlayerStats { get; } = new();
        public Mock<IBotClient> Bot { get; } = new();
        public Mock<IUserReader> Users { get; } = new();
        public Mock<IBus> Bus { get; } = new();
        public WeeklyTournamentSaga Saga { get; }

        public HandlerContext(Chart chart, MixEnum mix = MixEnum.Phoenix, DateTimeOffset? expiration = null,
            DateTimeOffset? now = null)
        {
            _mix = mix;
            WeeklyTournies.Setup(w => w.GetWeeklyCharts(mix, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new WeeklyTournamentChart(chart.Id, expiration ?? Now.AddDays(2)) });
            Charts.Setup(c => c.GetCharts(mix, It.IsAny<DifficultyLevel?>(),
                    It.IsAny<ChartType?>(),
                    It.Is<IEnumerable<Guid>>(ids => ids != null),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { chart });

            Saga = BuildSaga(charts: Charts, weeklyTournies: WeeklyTournies, playerStats: PlayerStats,
                bus: Bus, dateTime: FakeDateTime.At(now ?? Now));
        }

        public void GivenStats(double singlesCompetitive, double doublesCompetitive)
        {
            PlayerStats.Setup(s => s.GetStats(_mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PlayerStatsRecord(Guid.NewGuid(), TotalRating: 0, HighestLevel: 1,
                    ClearCount: 0, CoOpRating: 0, CoOpScore: 0, SkillRating: 0, SkillScore: 0,
                    SkillLevel: 0, SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0,
                    DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0,
                    CompetitiveLevel: (singlesCompetitive + doublesCompetitive) / 2,
                    SinglesCompetitiveLevel: singlesCompetitive,
                    DoublesCompetitiveLevel: doublesCompetitive));
        }

        public void GivenNoExistingEntries(Guid chartId)
        {
            GivenExistingEntries(chartId, Array.Empty<WeeklyTournamentEntry>());
        }

        public void GivenExistingEntries(Guid chartId, IEnumerable<WeeklyTournamentEntry> entries,
            ChallengeEntrySource source = ChallengeEntrySource.Official)
        {
            var frozen = entries.ToArray();
            WeeklyTournies.Setup(w => w.GetEntries(_mix, chartId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(frozen);
            WeeklyTournies.Setup(w => w.GetEntriesWithSources(_mix, chartId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(frozen.Select(e => (e, source)).ToArray());
        }
    }

    private static ChartPickerContext ExpiredWeekContext()
    {
        var ctx = new ChartPickerContext();
        ctx.WeeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new WeeklyTournamentChart(Guid.NewGuid(), Now.AddDays(-1))
            });
        ctx.WeeklyTournies.Setup(w => w.GetEntriesWithSources(MixEnum.Phoenix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(WeeklyTournamentEntry, ChallengeEntrySource)>());
        ctx.WeeklyTournies.Setup(w => w.GetAlreadyPlayedCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Guid>());
        ctx.GivenChartList(ctx.Charts.Values);
        return ctx;
    }

    private static IEnumerable<Chart> ReplaceCoOp3WithBoth(IDictionary<string, Chart> charts, Chart additional)
    {
        return charts.Values.Append(additional);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-009")]
    public async Task WeeklyBoardRanksTopThreeAndFindsTheCallersRow()
    {
        var chartId = Guid.NewGuid();
        var me = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(chartId, Now.AddDays(3)) });
        WithLiveEntries(weeklyTournies, new[]
        {
            Entry(chartId, 990_000), Entry(chartId, 980_000), Entry(chartId, 970_000),
            Entry(chartId, 960_000, me), Entry(chartId, 950_000)
        });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, users: UsersEcho());

        var view = await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix, UserId: me),
            CancellationToken.None);

        Assert.True(view.IsLive);
        var summary = Assert.Single(view.Charts);
        Assert.Equal(5, summary.EntryCount);
        Assert.Equal(new[] { 1, 2, 3 }, summary.TopPlaces.Select(p => p.Place).ToArray());
        Assert.All(summary.TopPlaces, p => Assert.NotNull(p.Player));
        Assert.Equal(4, summary.MyRow!.Place);
        Assert.Equal(me, summary.MyRow.Entry.UserId);
    }

    [Fact]
    public async Task WeeklyBoardShipsBothLaddersSoTheRelevantSwitchRenumbers()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var sandbagger = Guid.NewGuid();
        var second = Guid.NewGuid();
        var third = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(chart.Id, Now.AddDays(3)) });
        WithLiveEntries(weeklyTournies, new[]
        {
            new WeeklyTournamentEntry(sandbagger, chart.Id, 995_000, PhoenixPlate.PerfectGame, false, null, 24.0),
            new WeeklyTournamentEntry(second, chart.Id, 970_000, PhoenixPlate.SuperbGame, false, null, 20.0),
            new WeeklyTournamentEntry(third, chart.Id, 960_000, PhoenixPlate.SuperbGame, false, null, 19.4)
        });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { chart }),
            users: UsersEcho());

        var view = await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix), CancellationToken.None);

        var summary = Assert.Single(view.Charts);
        Assert.Equal(3, summary.EntryCount);
        Assert.Equal(2, summary.InRangeEntryCount);

        var topSandbagger = summary.TopPlaces.Single(r => r.Entry.UserId == sandbagger);
        Assert.False(topSandbagger.WasWithinRange);
        Assert.Null(topSandbagger.InRangePlace);
        var topSecond = summary.TopPlaces.Single(r => r.Entry.UserId == second);
        Assert.True(topSecond.WasWithinRange);
        Assert.Equal(2, topSecond.Place);
        Assert.Equal(1, topSecond.InRangePlace);

        Assert.Equal(new[] { second, third }, summary.InRangeTopPlaces.Select(r => r.Entry.UserId).ToArray());
        Assert.Equal(new[] { 2, 3 }, summary.InRangeTopPlaces.Select(r => r.Place).ToArray());
        Assert.Equal(new int?[] { 1, 2 }, summary.InRangeTopPlaces.Select(r => r.InRangePlace).ToArray());
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-004")]
    public async Task WeeklyBoardComesBackInCanonicalOrderNotTheOrderItWasWritten()
    {
        var s18 = new ChartBuilder().WithType(ChartType.Single).WithLevel(18).WithSongName("s18").Build();
        var s21 = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).WithSongName("s21").Build();
        var d21 = new ChartBuilder().WithType(ChartType.Double).WithLevel(21).WithSongName("d21").Build();
        var coOp5 = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(5).WithSongName("coop5").Build();
        var coOp2 = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).WithSongName("coop2").Build();
        var drawn = new[] { coOp2, s18, coOp5, d21, s21 };
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(drawn.Select(c => new WeeklyTournamentChart(c.Id, Now.AddDays(3))).ToArray());
        WithLiveEntries(weeklyTournies, Array.Empty<WeeklyTournamentEntry>());
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(drawn), users: UsersEcho());

        var view = await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(new[] { s21.Id, d21.Id, s18.Id, coOp5.Id, coOp2.Id },
            view.Charts.Select(c => c.ChartId).ToArray());
    }

    [Fact]
    public async Task WeeklyBoardFlagsSuggestedChartsOnlyForCalibratedPlayers()
    {
        var inBand = new ChartBuilder().WithType(ChartType.Single).WithLevel(18).WithSongName("in").Build();
        var outOfBand = new ChartBuilder().WithType(ChartType.Single).WithLevel(24).WithSongName("out").Build();
        var me = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new WeeklyTournamentChart(inBand.Id, Now.AddDays(3)),
                new WeeklyTournamentChart(outOfBand.Id, Now.AddDays(3))
            });
        WithLiveEntries(weeklyTournies, Array.Empty<WeeklyTournamentEntry>());
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { inBand, outOfBand }),
            playerStats: StatsWith(singles: 18.0, doubles: 12.0), users: UsersEcho());

        var view = await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix, UserId: me),
            CancellationToken.None);

        Assert.True(view.SuggestionsAvailable);
        Assert.True(view.Charts.Single(c => c.ChartId == inBand.Id).IsSuggested);
        Assert.False(view.Charts.Single(c => c.ChartId == outOfBand.Id).IsSuggested);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-027")]
    public async Task WeeklyBoardSkipsSuggestionsWhenStatsAreUncalibrated()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(18).Build();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(chart.Id, Now.AddDays(3)) });
        WithLiveEntries(weeklyTournies, Array.Empty<WeeklyTournamentEntry>());
        var saga = BuildSaga(weeklyTournies: weeklyTournies, playerStats: StatsWith(singles: 8.0, doubles: 5.0),
            users: UsersEcho());

        var view = await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix, UserId: Guid.NewGuid()),
            CancellationToken.None);

        Assert.False(view.SuggestionsAvailable);
        Assert.False(view.Charts.Single().IsSuggested);
    }

    [Fact]
    public async Task WeeklyBoardScopesEveryChartToTheCommunityFilter()
    {
        var chartId = Guid.NewGuid();
        var member = Guid.NewGuid();
        var outsider = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(chartId, Now.AddDays(3)) });
        WithLiveEntries(weeklyTournies, new[]
            { Entry(chartId, 990_000, outsider), Entry(chartId, 950_000, member) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, users: UsersEcho());

        var view = await saga.Handle(
            new GetWeeklyBoardQuery(MixEnum.Phoenix, OnlyUserIds: new[] { member }),
            CancellationToken.None);

        var summary = Assert.Single(view.Charts);
        Assert.Equal(1, summary.EntryCount);
        Assert.Equal(member, Assert.Single(summary.TopPlaces).Entry.UserId);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task WeeklyBoardReadsAFinishedWeekFromItsHistories()
    {
        var week = Now.AddDays(-14);
        var chartId = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetPastEntries(MixEnum.Phoenix, week, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Entry(chartId, 990_000) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, users: UsersEcho());

        var view = await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix, WeekStart: week),
            CancellationToken.None);

        Assert.False(view.IsLive);
        var summary = Assert.Single(view.Charts);
        Assert.Equal(chartId, summary.ChartId);
        Assert.Equal(week, summary.ExpirationDate);
        weeklyTournies.Verify(w => w.GetWeeklyCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyTotalsPriceWithTheMixOwnPumbility()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var weeklyTournies = MonthlyRepo(pastDates: Array.Empty<DateTimeOffset>(),
            liveCharts: new[] { new WeeklyTournamentChart(chart.Id, Now.AddDays(3)) },
            liveEntries: new[] { Entry(chart.Id, 995_000) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { chart }),
            users: UsersEcho());

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix), CancellationToken.None);

        var row = Assert.Single(view.Rows);
        var expected = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false)
            .GetScore(ChartType.Single, 20, 995_000, PhoenixPlate.SuperbGame);
        Assert.Equal(expected, row.Total);
        Assert.Equal(1, view.WeekInMonth);
        Assert.Equal(4, view.CountedPerPlayer);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyBrokenPlaysPriceAtZero()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var weeklyTournies = MonthlyRepo(pastDates: Array.Empty<DateTimeOffset>(),
            liveCharts: new[] { new WeeklyTournamentChart(chart.Id, Now.AddDays(3)) },
            liveEntries: new[] { Entry(chart.Id, 995_000, isBroken: true) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { chart }),
            users: UsersEcho());

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix), CancellationToken.None);

        var row = Assert.Single(view.Rows);
        Assert.Equal(0, row.Total);
        Assert.Equal(0, Assert.Single(row.AllCounted).Points);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyCombinedViewExcludesCoOpCharts()
    {
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).Build();
        var weeklyTournies = MonthlyRepo(pastDates: Array.Empty<DateTimeOffset>(),
            liveCharts: new[] { new WeeklyTournamentChart(coOp.Id, Now.AddDays(3)) },
            liveEntries: new[] { Entry(coOp.Id, 990_000) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { coOp }),
            users: UsersEcho());

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Empty(view.Rows);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyCoOpViewRanksByRawScore()
    {
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).Build();
        var higher = Guid.NewGuid();
        var lower = Guid.NewGuid();
        var weeklyTournies = MonthlyRepo(pastDates: Array.Empty<DateTimeOffset>(),
            liveCharts: new[] { new WeeklyTournamentChart(coOp.Id, Now.AddDays(3)) },
            liveEntries: new[] { Entry(coOp.Id, 900_000, lower), Entry(coOp.Id, 950_000, higher) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { coOp }),
            users: UsersEcho());

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix, Type: ChartType.CoOp),
            CancellationToken.None);

        Assert.Equal(new[] { higher, lower }, view.Rows.Select(r => r.Player!.Id).ToArray());
        Assert.Equal(950_000, view.Rows[0].Total);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyCountsBestFourPerWeekOfTheWindow()
    {
        var now = new DateTimeOffset(2026, 5, 20, 12, 0, 0, TimeSpan.Zero);
        var me = Guid.NewGuid();
        var charts = Enumerable.Range(0, 14)
            .Select(i => new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithSongName($"c{i}").Build())
            .ToArray();
        var pastDates = new[]
        {
            new DateTimeOffset(2026, 5, 11, 5, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 5, 18, 5, 0, 0, TimeSpan.Zero)
        };
        var weeklyTournies = MonthlyRepo(pastDates,
            liveCharts: new[] { new WeeklyTournamentChart(charts[0].Id, now.AddDays(3)) },
            liveEntries: charts.Take(7).Select(c => Entry(c.Id, 995_000, me)).ToArray(),
            pastEntries: charts.Skip(7).Select(c => Entry(c.Id, 995_000, me)).ToArray());
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(charts),
            users: UsersEcho(), dateTime: FakeDateTime.At(now));

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(3, view.WeekInMonth);
        Assert.Equal(12, view.CountedPerPlayer);
        var row = Assert.Single(view.Rows);
        Assert.Equal(12, row.AllCounted.Count);
        Assert.Equal(4, row.TopFour.Count);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyAttributesWeeksToTheMonthTheirBoardStartedIn()
    {
        var now = new DateTimeOffset(2026, 5, 20, 12, 0, 0, TimeSpan.Zero);
        var aprilsWeek = new DateTimeOffset(2026, 5, 4, 5, 0, 0, TimeSpan.Zero);
        var maysWeek = new DateTimeOffset(2026, 5, 11, 5, 0, 0, TimeSpan.Zero);
        var weeklyTournies = MonthlyRepo(new[] { aprilsWeek, maysWeek },
            liveCharts: Array.Empty<WeeklyTournamentChart>(),
            liveEntries: Array.Empty<WeeklyTournamentEntry>());
        var saga = BuildSaga(weeklyTournies: weeklyTournies, users: UsersEcho(),
            dateTime: FakeDateTime.At(now));

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(2, view.WeekInMonth);
        weeklyTournies.Verify(w => w.GetPastEntries(MixEnum.Phoenix,
            It.Is<IReadOnlyCollection<DateTimeOffset>>(dates => dates.Single() == maysWeek),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyTieBreaksEqualTotalsByRawScoreSum()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var bandFloor = (int)PhoenixLetterGrade.AA.GetMinimumScoreFor(MixEnum.Phoenix);
        var higherRaw = Guid.NewGuid();
        var lowerRaw = Guid.NewGuid();
        var weeklyTournies = MonthlyRepo(pastDates: Array.Empty<DateTimeOffset>(),
            liveCharts: new[] { new WeeklyTournamentChart(chart.Id, Now.AddDays(3)) },
            liveEntries: new[] { Entry(chart.Id, bandFloor, lowerRaw), Entry(chart.Id, bandFloor + 100, higherRaw) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { chart }),
            users: UsersEcho());

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(view.Rows[0].Total, view.Rows[1].Total);
        Assert.Equal(new[] { higherRaw, lowerRaw }, view.Rows.Select(r => r.Player!.Id).ToArray());
        Assert.Equal(new[] { 1, 2 }, view.Rows.Select(r => r.Place).ToArray());
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task MonthlyPastMonthNeverReadsTheLiveBoard()
    {
        var now = new DateTimeOffset(2026, 5, 20, 12, 0, 0, TimeSpan.Zero);
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var anchor = new DateTimeOffset(2026, 4, 13, 5, 0, 0, TimeSpan.Zero);
        var aprilDates = new[] { anchor, new DateTimeOffset(2026, 4, 20, 5, 0, 0, TimeSpan.Zero) };
        var weeklyTournies = MonthlyRepo(aprilDates,
            liveCharts: Array.Empty<WeeklyTournamentChart>(),
            liveEntries: Array.Empty<WeeklyTournamentEntry>(),
            pastEntries: new[] { Entry(chart.Id, 995_000) });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, charts: ChartsReturning(new[] { chart }),
            users: UsersEcho(), dateTime: FakeDateTime.At(now));

        var view = await saga.Handle(new GetMonthlyLeaderboardQuery(MixEnum.Phoenix, AnchorWeek: anchor),
            CancellationToken.None);

        Assert.Equal(2, view.WeekInMonth);
        Assert.Equal(new DateTimeOffset(2026, 4, 19, 5, 0, 0, TimeSpan.Zero), view.WindowEnd);
        weeklyTournies.Verify(w => w.GetEntries(It.IsAny<MixEnum>(), It.IsAny<Guid?>(),
            It.IsAny<CancellationToken>()), Times.Never);
        weeklyTournies.Verify(w => w.GetWeeklyCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task WeeklyBoardRowsCarryTheirTrustSource()
    {
        var chartId = Guid.NewGuid();
        var verified = Guid.NewGuid();
        var selfReported = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(chartId, Now.AddDays(3)) });
        weeklyTournies.Setup(w => w.GetEntriesWithSources(MixEnum.Phoenix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (Entry(chartId, 990_000, verified), ChallengeEntrySource.Official),
                (Entry(chartId, 950_000, selfReported), ChallengeEntrySource.Manual)
            });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, users: UsersEcho());

        var view = await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix), CancellationToken.None);

        var rows = view.Charts.Single().TopPlaces;
        Assert.Equal(ChallengeEntrySource.Official, rows.Single(r => r.Entry.UserId == verified).Source);
        Assert.Equal(ChallengeEntrySource.Manual, rows.Single(r => r.Entry.UserId == selfReported).Source);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-006")]
    public async Task RegisterStampsManualByDefaultAndOfficialFromTheImport()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 18.5, doublesCompetitive: 12.0);
        ctx.GivenNoExistingEntries(chart.Id);

        await ctx.Saga.Handle(new RegisterWeeklyChartScoreCommand(Entry(chart.Id, 900_000)),
            CancellationToken.None);
        await ctx.Saga.Consume(BuildContext(ScoreImportCompletedEvent.Create(
            new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero),
            ScoreImportCompletedEvent.OfficialImportSource, Guid.NewGuid(), MixEnum.Phoenix,
            new[] { new ScoreImportCompletedEvent.ImportedScore(chart.Id, 950_000, "SuperbGame", false) })));

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix, It.IsAny<WeeklyTournamentEntry>(),
            ChallengeEntrySource.Manual, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix, It.IsAny<WeeklyTournamentEntry>(),
            ChallengeEntrySource.Official, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task RegisterNeverDemotesAVerifiedScoreOrWipesItsPhoto()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var photo = new Uri("https://images.example/proof.png");
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenExistingEntries(chart.Id,
            new[] { Entry(chart.Id, 950_000, userId) with { PhotoUrl = photo } });

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, 900_000, userId)),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.Is<WeeklyTournamentEntry>(e => e.Score == (PhoenixScore)950_000 && e.PhotoUrl == photo),
            ChallengeEntrySource.Official, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-008")]
    public async Task RegisterTakesTheManualSourceWhenTheManualScoreWins()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var ctx = new HandlerContext(chart);
        ctx.GivenStats(singlesCompetitive: 20, doublesCompetitive: 20);
        ctx.GivenExistingEntries(chart.Id, new[] { Entry(chart.Id, 900_000, userId) });

        await ctx.Saga.Handle(
            new RegisterWeeklyChartScoreCommand(Entry(chart.Id, 980_000, userId)),
            CancellationToken.None);

        ctx.WeeklyTournies.Verify(w => w.SaveEntry(MixEnum.Phoenix,
            It.Is<WeeklyTournamentEntry>(e => e.Score == (PhoenixScore)980_000),
            ChallengeEntrySource.Manual, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static void WithLiveEntries(Mock<IWeeklyTournamentRepository> mock,
        WeeklyTournamentEntry[] entries, ChallengeEntrySource source = ChallengeEntrySource.Official)
    {
        mock.Setup(w => w.GetEntries(MixEnum.Phoenix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries);
        mock.Setup(w => w.GetEntriesWithSources(MixEnum.Phoenix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.Select(e => (e, source)).ToArray());
    }

    [Fact]
    public async Task ChartBoardReturnsEveryRowRankedWithItsSource()
    {
        var chartId = Guid.NewGuid();
        var official = Guid.NewGuid();
        var selfReported = Guid.NewGuid();
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetEntriesWithSources(MixEnum.Phoenix, chartId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                (Entry(chartId, 950_000, selfReported), ChallengeEntrySource.Manual),
                (Entry(chartId, 990_000, official), ChallengeEntrySource.Official)
            });
        var saga = BuildSaga(weeklyTournies: weeklyTournies, users: UsersEcho());

        var rows = await saga.Handle(new GetWeeklyChartBoardQuery(chartId, MixEnum.Phoenix), CancellationToken.None);

        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.Place).ToArray());
        Assert.Equal(official, rows[0].Entry.UserId);
        Assert.Equal(ChallengeEntrySource.Official, rows[0].Source);
        Assert.Equal(ChallengeEntrySource.Manual, rows[1].Source);
        Assert.All(rows, r => Assert.NotNull(r.Player));
    }

    private static Mock<IUserReader> UsersEcho(params User[] known)
    {
        var mock = new Mock<IUserReader>();
        mock.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) =>
                ids.Select(id => known.FirstOrDefault(k => k.Id == id)
                                 ?? new UserBuilder().WithId(id).Build()).ToArray());
        return mock;
    }

    private static Mock<IPlayerStatsReader> StatsWith(double singles, double doubles)
    {
        var mock = new Mock<IPlayerStatsReader>();
        mock.Setup(s => s.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(Guid.NewGuid(), TotalRating: 0, HighestLevel: 1, ClearCount: 0,
                CoOpRating: 0, CoOpScore: 0, SkillRating: 0, SkillScore: 0, SkillLevel: 0, SinglesRating: 0,
                SinglesScore: 0, SinglesLevel: 0, DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0,
                CompetitiveLevel: (singles + doubles) / 2, SinglesCompetitiveLevel: singles,
                DoublesCompetitiveLevel: doubles));
        return mock;
    }

    private static Mock<IChartRepository> ChartsReturning(IEnumerable<Chart> charts)
    {
        var mock = new Mock<IChartRepository>();
        mock.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        return mock;
    }

    private static Mock<IWeeklyTournamentRepository> MonthlyRepo(
        IReadOnlyCollection<DateTimeOffset> pastDates,
        IReadOnlyCollection<WeeklyTournamentChart> liveCharts,
        IReadOnlyCollection<WeeklyTournamentEntry> liveEntries,
        IReadOnlyCollection<WeeklyTournamentEntry>? pastEntries = null)
    {
        var mock = new Mock<IWeeklyTournamentRepository>();
        mock.Setup(w => w.GetPastDates(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pastDates);
        mock.Setup(w => w.GetPastEntries(MixEnum.Phoenix, It.IsAny<IReadOnlyCollection<DateTimeOffset>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(pastEntries ?? Array.Empty<WeeklyTournamentEntry>());
        mock.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(liveCharts);
        mock.Setup(w => w.GetEntries(MixEnum.Phoenix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(liveEntries);
        return mock;
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-017")]
    [InlineData(MixEnum.Phoenix2, ChartType.Double)]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble)]
    public async Task NotYetFeaturedAreTheChartsARotationCanDrawAndHasNotDrawnHardestFirst(MixEnum mix, ChartType doubles)
    {
        Chart On(ChartType type, int level, string song) => new ChartBuilder().WithType(type).WithLevel(level).WithMix(mix).WithSongName(song).Build();
        var (s26, s25A, s25B, d25, s10, coOp5, coOp2) = (On(ChartType.Single, 26, "Paradoxx"), On(ChartType.Single, 25, "Appassionata"), On(ChartType.Single, 25, "Neo Catharsis"),
            On(doubles, 25, "1950"), On(ChartType.Single, 10, "Conflict"), On(ChartType.CoOp, 5, "Bee"), On(ChartType.CoOp, 2, "Bee"));
        var (tooEasy, featured) = (On(ChartType.Single, 9, "Bee"), On(doubles, 27, "1950"));
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(mix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { coOp2, s10, d25, featured, s25B, tooEasy, coOp5, s26, s25A });
        var weeklyTournies = new Mock<IWeeklyTournamentRepository>();
        weeklyTournies.Setup(w => w.GetAlreadyPlayedCharts(mix, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { featured.Id, Guid.NewGuid() });

        var notYet = await BuildSaga(charts, weeklyTournies).Handle(new GetChartsNotYetFeaturedQuery(mix), CancellationToken.None);

        Assert.Equal(new[] { s26, s25A, s25B, d25, s10, coOp5, coOp2 }, notYet);
    }

    private sealed class ChartPickerContext
    {
        public Mock<IChartRepository> Charts_ { get; } = new();
        public Mock<IWeeklyTournamentRepository> WeeklyTournies { get; } = new();
        public Mock<IPlayerStatsReader> PlayerStats { get; } = new();
        public Mock<IBotClient> Bot { get; } = new();
        public Mock<IUserReader> Users { get; } = new();
        public Mock<IBus> Bus { get; } = new();
        public Mock<IRandomNumberGenerator> Random { get; } = new();
        public IDictionary<string, Chart> Charts { get; }
        public WeeklyTournamentSaga Saga { get; private set; }

        public ChartPickerContext()
        {
            Charts = BuildRequiredChartFixture();
            Random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
            Saga = BuildSaga(charts: Charts_, weeklyTournies: WeeklyTournies, playerStats: PlayerStats,
                bus: Bus, random: Random);
        }

        public void GivenChartList(IEnumerable<Chart> charts)
        {
            Charts_.Setup(c => c.GetCharts(MixEnum.Phoenix, It.IsAny<DifficultyLevel?>(),
                    It.IsAny<ChartType?>(),
                    It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts);
        }

        private static IDictionary<string, Chart> BuildRequiredChartFixture() =>
            new Dictionary<string, Chart>
            {
                ["coop3"] = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).WithSongName("c3").Build(),
                ["coop4"] = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(4).WithSongName("c4").Build(),
                ["coop5"] = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(5).WithSongName("c5").Build(),
                ["single25"] = new ChartBuilder().WithType(ChartType.Single).WithLevel(25).WithSongName("s25").Build(),
                ["single26"] = new ChartBuilder().WithType(ChartType.Single).WithLevel(26).WithSongName("s26").Build(),
                ["double27"] = new ChartBuilder().WithType(ChartType.Double).WithLevel(27).WithSongName("d27").Build(),
                ["double28"] = new ChartBuilder().WithType(ChartType.Double).WithLevel(28).WithSongName("d28").Build(),
                ["double29"] = new ChartBuilder().WithType(ChartType.Double).WithLevel(29).WithSongName("d29").Build()
            };
    }

    private static WeeklyTournamentSaga BuildSaga(
        Mock<IChartRepository>? charts = null,
        Mock<IWeeklyTournamentRepository>? weeklyTournies = null,
        Mock<IPlayerStatsReader>? playerStats = null,
        Mock<IUserReader>? users = null,
        Mock<IBus>? bus = null,
        Mock<IDateTimeOffsetAccessor>? dateTime = null,
        Mock<IRandomNumberGenerator>? random = null,
        FinishedWeeks? finishedWeeks = null)
    {
        if (charts == null)
        {
            charts = new Mock<IChartRepository>();
            charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(),
                    It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Chart>());
        }

        weeklyTournies ??= new Mock<IWeeklyTournamentRepository>();
        playerStats ??= new Mock<IPlayerStatsReader>();
        users ??= new Mock<IUserReader>();
        bus ??= new Mock<IBus>();
        dateTime ??= FakeDateTime.At(Now);
        random ??= new Mock<IRandomNumberGenerator>();
        return new WeeklyTournamentSaga(charts.Object, weeklyTournies.Object, playerStats.Object,
            NullLogger<WeeklyTournamentSaga>.Instance, users.Object, bus.Object,
            dateTime.Object, random.Object, new MemoryCache(new MemoryCacheOptions()), finishedWeeks ?? new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())));
    }

    private static WeeklyTournamentEntry Entry(Guid chartId, int score, Guid? userId = null,
        bool isBroken = false) =>
        new(UserId: userId ?? Guid.NewGuid(), ChartId: chartId, Score: score,
            Plate: PhoenixPlate.SuperbGame, IsBroken: isBroken, PhotoUrl: null,
            CompetitiveLevel: 20);

    private static ConsumeContext<T> BuildContext<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }
}
