using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Commands;
using ScoreTracker.WeeklyChallenge.Domain;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChallengeEntriesChangedTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset WeekEnds = new(2026, 12, 28, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset DayEnds = new(2026, 12, 23, 5, 0, 0, TimeSpan.Zero);
    private static readonly Guid PlayerOne = Guid.NewGuid();

    private readonly List<string> _log = new();
    private readonly Mock<IBus> _bus = new();
    private readonly Mock<IContributionDeletionRepository> _deletions = new();
    private readonly Mock<IWeeklyTournamentRepository> _weeklyBoard = new();
    private readonly Mock<IDailyStepRepository> _dailyBoard = new();
    private readonly Chart _chart = new ChartBuilder().WithLevel(20).Build();
    private readonly Chart _second = new ChartBuilder().WithLevel(21).Build();
    private readonly Chart _elsewhere = new ChartBuilder().WithLevel(22).Build();
    private readonly WeeklyTournamentSaga _weekly;
    private readonly DailyStepSaga _daily;

    public ChallengeEntriesChangedTests()
    {
        _bus.Setup(b => b.Publish(It.IsAny<ChallengeEntriesChangedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<ChallengeEntriesChangedEvent, CancellationToken>((e, _) => _log.Add($"told {Name(e.UserId)} {e.Mix}"))
            .Returns(Task.CompletedTask);
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) =>
                new[] { _chart, _second, _elsewhere }.Where(c => ids == null || ids.Contains(c.Id)).ToArray());
        var ratings = new Mock<IPlayerStatsReader>();
        ratings.Setup(r => r.GetStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecordBuilder().Build());
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(PlayerOne).Build());

        _weeklyBoard.Setup(w => w.GetWeeklyCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeeklyTournamentChart(_chart.Id, WeekEnds), new WeeklyTournamentChart(_second.Id, WeekEnds) });
        _weeklyBoard.Setup(w => w.GetEntriesWithSources(It.IsAny<MixEnum>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(WeeklyTournamentEntry, ChallengeEntrySource)>());
        _weeklyBoard.Setup(w => w.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<WeeklyTournamentEntry>(),
                It.IsAny<ChallengeEntrySource>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .Callback<MixEnum, WeeklyTournamentEntry, ChallengeEntrySource, bool, CancellationToken>((mix, e, source, _, _) =>
                _log.Add($"saved {Name(e.UserId)} {mix} {source}"))
            .Returns(Task.CompletedTask);
        _dailyBoard.Setup(d => d.GetCurrentChart(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DailyStepBoard(_chart.Id, DayEnds.AddDays(-1), false, DayEnds));
        _dailyBoard.Setup(d => d.GetEntries(It.IsAny<MixEnum>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DailyStepEntry>());
        _dailyBoard.Setup(d => d.SaveEntry(It.IsAny<MixEnum>(), It.IsAny<DailyStepEntry>(), It.IsAny<CancellationToken>()))
            .Callback<MixEnum, DailyStepEntry, CancellationToken>((mix, e, _) =>
                _log.Add($"saved {Name(e.UserId)} {mix} {e.Source}"))
            .Returns(Task.CompletedTask);

        _weekly = new WeeklyTournamentSaga(charts.Object, _weeklyBoard.Object, ratings.Object,
            NullLogger<WeeklyTournamentSaga>.Instance, Mock.Of<IUserReader>(), _bus.Object, FakeDateTime.At(Now).Object,
            Mock.Of<IRandomNumberGenerator>(), new MemoryCache(new MemoryCacheOptions()), new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())));
        _daily = new DailyStepSaga(_dailyBoard.Object, charts.Object, ratings.Object, currentUser.Object,
            FakeDateTime.At(Now).Object, Mock.Of<IRandomNumberGenerator>(), Mock.Of<IUserReader>(), _bus.Object,
            NullLogger<DailyStepSaga>.Instance);
    }

    private static string Name(Guid userId) => userId == PlayerOne ? "PlayerOne" : "somebody";

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        return context.Object;
    }

    private static WeeklyTournamentEntry Entry(Chart chart, int score = 950_000)
    {
        return new WeeklyTournamentEntry(PlayerOne, chart.Id, score, PhoenixPlate.FairGame, false, null, 20);
    }

    private static PostedPlaysRecordedEvent Posted(MixEnum mix, params Chart[] charts)
    {
        return new PostedPlaysRecordedEvent(PlayerOne, mix, charts.Select(c =>
            new PostedPlaysRecordedEvent.PostedPlay(c.Id, 950_000, PhoenixPlate.FairGame, false, Now.AddHours(-1))).ToArray());
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task ATypedEntryIsAnnouncedOnceItIsSaved()
    {
        await _weekly.Handle(new RegisterWeeklyChartScoreCommand(Entry(_chart), MixEnum.Phoenix2, ChallengeEntrySource.Manual),
            CancellationToken.None);
        await _daily.Handle(new RecordDailyStepScoreCommand(950_000, PhoenixPlate.FairGame, MixEnum.Rise), CancellationToken.None);

        Assert.Equal(new[]
        {
            "saved PlayerOne Phoenix2 Manual", "told PlayerOne Phoenix2",
            "saved PlayerOne Rise Manual", "told PlayerOne Rise"
        }, _log);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AnImportedEntryIsAnnouncedOnceItIsSavedAndAScoreOffTheBoardIsNot()
    {
        await _weekly.Consume(Message(ScoreImportCompletedEvent.Create(Now,
            ScoreImportCompletedEvent.OfficialImportSource, PlayerOne, MixEnum.Phoenix2, new[]
        {
            new ScoreImportCompletedEvent.ImportedScore(_chart.Id, 950_000, "FairGame", false),
            new ScoreImportCompletedEvent.ImportedScore(_elsewhere.Id, 950_000, "FairGame", false),
            new ScoreImportCompletedEvent.ImportedScore(_second.Id, 880_000, null, true)
        })));
        await _daily.Consume(Message(new DailyStepScoreObservedEvent(PlayerOne, MixEnum.Phoenix, _chart.Id, 950_000,
            "FairGame", false, 950_000, "FairGame")));

        Assert.Equal(new[]
        {
            "saved PlayerOne Phoenix2 Official", "told PlayerOne Phoenix2", "saved PlayerOne Phoenix2 Official",
            "told PlayerOne Phoenix2", "saved PlayerOne Phoenix Official", "told PlayerOne Phoenix"
        }, _log);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AToolsEntryIsAnnouncedOnceItIsSaved()
    {
        await _weekly.Consume(Message(Posted(MixEnum.Rise, _chart, _elsewhere)));
        await _daily.Consume(Message(Posted(MixEnum.RiseArcade, _chart, _elsewhere)));

        Assert.Equal(new[]
        {
            "saved PlayerOne Rise Tool", "told PlayerOne Rise", "saved PlayerOne RiseArcade Tool", "told PlayerOne RiseArcade"
        }, _log);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task AnEntryThatChangesNoPlaceIsAnnouncedToo()
    {
        _weeklyBoard.Setup(w => w.GetEntriesWithSources(MixEnum.Phoenix2, _chart.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { (Entry(_chart, 900_000), ChallengeEntrySource.Official) });

        await _weekly.Handle(new RegisterWeeklyChartScoreCommand(Entry(_chart), MixEnum.Phoenix2, ChallengeEntrySource.Manual),
            CancellationToken.None);

        Assert.Equal(new[] { "saved PlayerOne Phoenix2 Manual", "told PlayerOne Phoenix2" }, _log);
        _bus.Verify(b => b.Publish(It.IsAny<UserWeeklyChartsProgressedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task WhatIsntSavedIsntAnnounced()
    {
        _dailyBoard.Setup(d => d.GetEntries(MixEnum.Phoenix2, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new DailyStepEntry(PlayerOne, _chart.Id, 980_000, null, false, 20, ChallengeEntrySource.Official) });

        await _weekly.Handle(new RegisterWeeklyChartScoreCommand(Entry(_elsewhere), MixEnum.Phoenix2, ChallengeEntrySource.Manual),
            CancellationToken.None);
        await _daily.Handle(new RecordDailyStepScoreCommand(950_000, null, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Empty(_log);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    [Trait("Verifies", "WEEKLY-023")]
    public async Task DeletedEntriesAreAnnouncedOnEveryMixWithABoardOnceTheyAreGone()
    {
        _deletions.Setup(d => d.Delete(PlayerOne, It.IsAny<ContributionDeletionItems>(), It.IsAny<CancellationToken>()))
            .Callback(() => _log.Add("deleted")).Returns(Task.CompletedTask);
        var consumer = new ContributionsDeletionConsumer(_deletions.Object, _bus.Object, new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())));

        await consumer.Consume(Message(new ContributionsDeletionRequestedEvent(PlayerOne,
            ContributionDeletionItems.WeeklyAndDailyStep)));

        Assert.Equal(new[]
        {
            "deleted", "told PlayerOne Phoenix", "told PlayerOne Phoenix2", "told PlayerOne Rise", "told PlayerOne RiseArcade"
        }, _log.Take(1).Concat(_log.Skip(1).Order(StringComparer.Ordinal)));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task DeletingAnotherKindOfContributionAnnouncesNothing()
    {
        var others = Enum.GetValues<ContributionDeletionItems>().Where(i => i != ContributionDeletionItems.WeeklyAndDailyStep
                && !i.HasFlag(ContributionDeletionItems.WeeklyAndDailyStep)).ToArray();
        var consumer = new ContributionsDeletionConsumer(_deletions.Object, _bus.Object, new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())));

        foreach (var item in others)
            await consumer.Consume(Message(new ContributionsDeletionRequestedEvent(PlayerOne, item)));

        Assert.NotEmpty(others);
        Assert.Empty(_log);
    }
}
