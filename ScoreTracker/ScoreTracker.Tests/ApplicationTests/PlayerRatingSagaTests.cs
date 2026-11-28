using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts.Commands;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.PlayerProgress.Wiring;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PlayerRatingSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Verifies", "RATING-001")]
    public async Task UserCreatedSavesZeroedStatsRecord()
    {
        var stats = new Mock<IPlayerStatsRepository>();
        var saga = BuildSaga(stats: stats);
        var userId = Guid.NewGuid();

        await saga.Consume(BuildContext(new UserCreatedEvent(userId)));

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, userId,
            It.Is<PlayerStatsRecord>(p => p.UserId == userId && p.TotalRating == 0
                                          && p.ClearCount == 0 && p.HighestLevel == DifficultyLevel.From(1)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RATING-003")]
    public async Task GetTop50ForPlayerExcludesCoOpCharts()
    {
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).Build();
        var charts = ChartsMockReturning(new[] { single, coOp });
        var scores = ScoresMockReturning(Guid.NewGuid(), new[]
        {
            Score(single.Id, 950000),
            Score(coOp.Id, 990000)
        });
        var saga = BuildSaga(charts: charts, scores: scores);

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(Guid.NewGuid(), ChartType: null),
            CancellationToken.None)).ToArray();

        Assert.Single(result);
        Assert.Equal(single.Id, result[0].ChartId);
    }

    // A pool slot is worth having only if the chart in it is. These three rate zero PUMBILITY
    // for three different reasons and all held slots until they were dropped — and the fiftieth
    // slot is the bar every projected gain on /Pumbility is measured against, so one of them
    // sitting there prints every suggestion's whole value as if it displaced nothing.
    [Fact]
    [Trait("Verifies", "RATING-003")]
    public async Task GetTop50ForPlayerExcludesChartsBelowLevelTen()
    {
        var counting = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        // DifficultyLevel.BaseRating is zero under level 10, so a perfect run on one pays nothing.
        var subTen = new ChartBuilder().WithType(ChartType.Single).WithLevel(9).Build();
        var charts = ChartsMockReturning(new[] { counting, subTen });
        var scores = ScoresMockReturning(Guid.NewGuid(), new[]
        {
            Score(counting.Id, 800000),
            Score(subTen.Id, 1000000)
        });
        var saga = BuildSaga(charts: charts, scores: scores);

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(Guid.NewGuid(), ChartType: null),
            CancellationToken.None)).ToArray();

        Assert.Single(result);
        Assert.Equal(counting.Id, result[0].ChartId);
    }

    [Fact]
    public async Task GetTop50ForPlayerExcludesHalfDoublePerformanceCharts()
    {
        var counting = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var halfDouble = new ChartBuilder().WithType(ChartType.SinglePerformance).WithLevel(20).Build();
        var charts = ChartsMockReturning(new[] { counting, halfDouble });
        var scores = ScoresMockReturning(Guid.NewGuid(), new[]
        {
            Score(counting.Id, 800000),
            Score(halfDouble.Id, 1000000)
        });
        var saga = BuildSaga(charts: charts, scores: scores);

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(Guid.NewGuid(), ChartType: null),
            CancellationToken.None)).ToArray();

        Assert.Single(result);
        Assert.Equal(counting.Id, result[0].ChartId);
    }

    [Fact]
    public async Task GetTop50ForPlayerExcludesChartsBelowLevelTenOnPhoenix2()
    {
        var counting = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var subTen = new ChartBuilder().WithType(ChartType.Single).WithLevel(9).Build();
        var charts = ChartsMockReturning(new[] { counting, subTen }, MixEnum.Phoenix2);
        var scores = ScoresMockReturning(Guid.NewGuid(), new[]
        {
            Score(counting.Id, 800000),
            Score(subTen.Id, 1000000)
        }, MixEnum.Phoenix2);
        var saga = BuildSaga(charts: charts, scores: scores);

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(Guid.NewGuid(), ChartType: null, Mix: MixEnum.Phoenix2),
            CancellationToken.None)).ToArray();

        Assert.Single(result);
        Assert.Equal(counting.Id, result[0].ChartId);
    }

    [Fact]
    public async Task GetTop50ForPlayerFiltersByChartTypeWhenSpecified()
    {
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var dbl = new ChartBuilder().WithType(ChartType.Double).WithLevel(17).Build();
        var charts = ChartsMockReturning(new[] { single, dbl });
        var scores = ScoresMockReturning(Guid.NewGuid(), new[]
        {
            Score(single.Id, 950000),
            Score(dbl.Id, 950000)
        });
        var saga = BuildSaga(charts: charts, scores: scores);

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(Guid.NewGuid(), ChartType.Double),
            CancellationToken.None)).ToArray();

        Assert.Single(result);
        Assert.Equal(dbl.Id, result[0].ChartId);
    }

    [Fact]
    [Trait("Verifies", "RATING-004")]
    public async Task GetTop50ForPlayerRespectsCountLimitAndOrdersByRatingDescending()
    {
        var c1 = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var c2 = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var c3 = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var charts = ChartsMockReturning(new[] { c1, c2, c3 });
        // Higher score = higher Pumbility rating for same chart type/level.
        var scores = ScoresMockReturning(Guid.NewGuid(), new[]
        {
            Score(c1.Id, 800000),
            Score(c2.Id, 990000),
            Score(c3.Id, 900000)
        });
        var saga = BuildSaga(charts: charts, scores: scores);

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(Guid.NewGuid(), ChartType: null, Count: 2),
            CancellationToken.None)).ToArray();

        Assert.Equal(2, result.Length);
        Assert.Equal(c2.Id, result[0].ChartId); // 990000 first
        Assert.Equal(c3.Id, result[1].ChartId); // 900000 second
    }

    [Theory]
    [InlineData(null, 100)]
    [InlineData(ChartType.Single, 50)]
    [InlineData(ChartType.Double, 50)]
    [Trait("Verifies", "RATING-008")]
    public async Task GetTop50CompetitiveTakesOneHundredForAllAndFiftyForFilteredType(
        ChartType? requestType, int expectedTakeCount)
    {
        // Build 120 charts so the take limit is observable for both 100 (no filter) and 50 (filtered).
        var charts = Enumerable.Range(0, 120)
            .Select(i => new ChartBuilder().WithType(i % 2 == 0 ? ChartType.Single : ChartType.Double)
                .WithLevel(15 + (i % 5)).Build())
            .ToArray();
        var chartsMock = ChartsMockReturning(charts);
        var scores = ScoresMockReturning(Guid.NewGuid(),
            charts.Select((c, i) => Score(c.Id, 800000 + i * 100)).ToArray());
        var saga = BuildSaga(charts: chartsMock, scores: scores);

        var result = (await saga.Handle(
            new GetTop50CompetitiveQuery(Guid.NewGuid(), requestType),
            CancellationToken.None)).ToArray();

        var matching = requestType == null
            ? charts.Length
            : charts.Count(c => c.Type == requestType);
        Assert.Equal(Math.Min(expectedTakeCount, matching), result.Length);
    }

    [Fact]
    [Trait("Verifies", "RATING-002")]
    public async Task RecalculateStatsCommandSavesNewStatsAndAlwaysPublishesStatsUpdatedEvent()
    {
        var userId = Guid.NewGuid();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ZeroStats(userId));
        var bus = new Mock<IBus>();
        var mediator = new Mock<IMediator>();
        var saga = BuildSaga(charts: ChartsMockReturning(Array.Empty<Chart>()),
            scores: ScoresMockReturning(userId, Array.Empty<RecordedPhoenixScore>()),
            stats: stats, bus: bus, mediator: mediator);

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, userId, It.IsAny<PlayerStatsRecord>(),
            It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(
            It.Is<PlayerStatsUpdatedEvent>(e => e.UserId == userId && e.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
        mediator.Verify(m => m.Publish(
            It.Is<PlayerStatsUpdatedEvent>(e => e.UserId == userId && e.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RATING-011")]
    public async Task RecalculateStatsCommandPublishesRatingsImprovedWhenSkillRatingIncreases()
    {
        var userId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ZeroStats(userId));
        var bus = new Mock<IBus>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, bus: bus);

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        bus.Verify(b => b.Publish(It.Is<PlayerRatingsImprovedEvent>(e => e.UserId == userId
                                                                         && e.NewTop50 > e.OldTop50
                                                                         && e.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-012")]
    public async Task CompetitiveGainFlagsTheScoresThatDroveIt()
    {
        // Singles competitive improved and the changed single's Fung score meets the
        // old level -> it gets the CompetitiveImprover highlight in its session.
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var highlights = new Mock<IScoreHighlightRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, highlights: highlights);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix, new[] { single.Id }, sessionId),
            CancellationToken.None);

        highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == single.Id && x.SessionId == sessionId
                && x.Flags == HighlightFlags.CompetitiveImprover)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-012")]
    public async Task AnImproverRowCarriesTheLevelItWasMeasuredAgainst()
    {
        // The flag compares each score against the level as the BATCH opened, then throws that
        // number away. It is per-batch and nothing downstream can recover it — the stats row
        // remembers only where the session ended — so the row has to carry it.
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var highlights = new Mock<IScoreHighlightRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, highlights: highlights);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix, new[] { single.Id }, sessionId),
            CancellationToken.None);

        // ZeroStats opens at a Singles competitive level of 0, and that is what the row must
        // report the score against — not the level the session finished on.
        highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == single.Id && x.Detail != null && x.Detail.CompetitiveBaseline == 0)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-013")]
    public async Task APumbilityGainIsCapturedForTheChartThatEarnedIt()
    {
        // A first score on an empty pool: nothing was displaced, so the chart is worth every
        // point it brought. Only the change set can say the seat was empty — which is why an
        // admin recalculation, having none, reports no gain at all.
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var highlights = new Mock<IScoreHighlightRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, highlights: highlights);

        await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Phoenix,
                new[] { single.Id }, sessionId,
                new[] { new PlayerScoresUpdatedEvent.ScoreChange(single.Id, true, null, 950000, null, false) }),
            CancellationToken.None);

        highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == single.Id && x.Detail != null && x.Detail.PumbilityGain > 0)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ANewPassAfterAStageBreakEntersThePoolRatherThanImprovingWithinIt()
    {
        // The break scored 990,000 and the clear scores 992,445, but the pool counts non-broken
        // scores only — so the chart held NO seat beforehand and is worth what it displaced, not
        // the 2,445-point difference between the two scores. Pricing the break as a clean pass
        // is what made a chart entering at #7 report "+2".
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var highlights = new Mock<IScoreHighlightRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 992445) }),
            stats: stats, highlights: highlights);

        await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Phoenix,
                new[] { single.Id }, sessionId,
                // IsNewPass with a non-null OldScore: the break that came before it.
                new[] { new PlayerScoresUpdatedEvent.ScoreChange(single.Id, true, 990000, 992445, null, false) }),
            CancellationToken.None);

        highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == single.Id && x.Detail != null && x.Detail.PumbilityGain > 100)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-013")]
    public async Task AnAdminRecalculationClaimsNoPumbilityGain()
    {
        // No change set means no old scores, and pricing every chart as if it had just arrived
        // would credit the whole pool to a maintenance run.
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var highlights = new Mock<IScoreHighlightRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, highlights: highlights);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix, new[] { single.Id }, sessionId),
            CancellationToken.None);

        highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w =>
                w.All(x => x.Detail == null || x.Detail.PumbilityGain == null)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-015")]
    public async Task RatingGainsBecomeSessionMilestones()
    {
        // Pumbility + Singles competitive gains capture; Doubles didn't gain and the
        // combined competitive is deliberately never a milestone.
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, milestones: milestones);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix, new[] { single.Id }, sessionId),
            CancellationToken.None);

        milestones.Verify(m => m.Append(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Any(x => x.Kind == MilestoneKind.PumbilityGain && x.SessionId == sessionId)
                && w.Any(x => x.Kind == MilestoneKind.SinglesCompetitiveGain)
                && w.All(x => x.Kind != MilestoneKind.DoublesCompetitiveGain)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RATING-012")]
    public async Task RepricingSweepStoresEveryPlayerAndAnnouncesNothing()
    {
        // The sweep's whole purpose is the stored numbers, and its whole risk is the
        // announcements. Every player here recomputes UPWARD from zero stored stats — the
        // exact condition that mints a PUMBILITY-gain milestone, a ratings-improved event
        // and a history row on the session path — so a sweep that forgot to stay quiet
        // would tell two players they gained on a day neither of them played.
        const MixEnum mix = MixEnum.Phoenix2;
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();

        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetUserIdsWithStats(mix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { userA, userB });
        stats.Setup(s => s.GetStats(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Guid id, CancellationToken _) => ZeroStats(id));

        var bus = new Mock<IBus>();
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var highlights = new Mock<IScoreHighlightRepository>();
        var recordStats = new Mock<IPhoenixRecordStatsRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }, mix),
            scores: ScoresMockReturning(userA, new[] { Score(single.Id, 950000) }, mix),
            stats: stats, bus: bus, milestones: milestones, highlights: highlights,
            recordStats: recordStats);

        await saga.Consume(BuildContext(new RecalculateMixRatingsCommand(mix)));

        // Both players re-priced, and their per-chart values with them.
        stats.Verify(s => s.SaveStats(mix, userA, It.IsAny<PlayerStatsRecord>(),
            It.IsAny<CancellationToken>()), Times.Once);
        stats.Verify(s => s.SaveStats(mix, userB, It.IsAny<PlayerStatsRecord>(),
            It.IsAny<CancellationToken>()), Times.Once);
        recordStats.Verify(r => r.UpdateScoreStats(mix, It.IsAny<Guid>(),
            It.IsAny<IEnumerable<PhoenixRecordStats>>(), It.IsAny<CancellationToken>()), Times.Exactly(2));

        // And nothing said about it.
        milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<PlayerMilestoneWrite>>(), It.IsAny<CancellationToken>()), Times.Never);
        bus.Verify(b => b.Publish(It.IsAny<PlayerRatingsImprovedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
        bus.Verify(b => b.Publish(It.IsAny<PlayerStatsUpdatedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
        highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<ScoreHighlightWrite>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RATING-012")]
    public async Task RepricingSweepKeepsGoingWhenOnePlayerFails()
    {
        // A mix-wide sweep that aborts on one bad account leaves the mix half re-priced with
        // no record of which half, and the operator's only recourse is to run it again and
        // hope. The failing player is simply skipped.
        const MixEnum mix = MixEnum.Phoenix2;
        var doomed = Guid.NewGuid();
        var healthy = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();

        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetUserIdsWithStats(mix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { doomed, healthy });
        stats.Setup(s => s.GetStats(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Guid id, CancellationToken _) => ZeroStats(id));
        stats.Setup(s => s.SaveStats(mix, doomed, It.IsAny<PlayerStatsRecord>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("this one account is broken"));

        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }, mix),
            scores: ScoresMockReturning(healthy, new[] { Score(single.Id, 950000) }, mix),
            stats: stats);

        await saga.Consume(BuildContext(new RecalculateMixRatingsCommand(mix)));

        stats.Verify(s => s.SaveStats(mix, healthy, It.IsAny<PlayerStatsRecord>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-012")]
    public async Task AdminRecalculationWithoutASessionWritesNoImproverFlags()
    {
        var userId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var highlights = new Mock<IScoreHighlightRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, highlights: highlights);

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<ScoreHighlightWrite>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    [Trait("Verifies", "RANKINGS-018")]
    public async Task ClimbingTheOfficialBoardMintsARankMilestone()
    {
        var userId = Guid.NewGuid();
        var stats = StatsMockWithRank(userId, 40);
        var milestones = new Mock<IPlayerMilestoneRepository>();
        // A one-seat board nobody outscores: any pool takes #1, up from the stored #40.
        var saga = BuildSaga(
            charts: ChartsMockReturning(Array.Empty<Chart>()),
            scores: ScoresMockReturning(userId, Array.Empty<RecordedPhoenixScore>()),
            stats: stats, milestones: milestones,
            officialBoards: BoardMockReturning(0));

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        milestones.Verify(m => m.Append(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.OfficialPumbilityRank && x.OldValue == 40 && x.NewValue == 1)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    public async Task ARankThatDidNotImproveMintsNothing()
    {
        // The guard that keeps an undo quiet: it republishes an empty score event through
        // this path, recomputing the pool lower. Announcing the seat it just cost the player
        // is the opposite of a milestone, so anything short of a climb mints nothing.
        var userId = Guid.NewGuid();
        var stats = StatsMockWithRank(userId, 1);
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(Array.Empty<Chart>()),
            scores: ScoresMockReturning(userId, Array.Empty<RecordedPhoenixScore>()),
            stats: stats, milestones: milestones,
            officialBoards: BoardMockReturning(0));

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.OfficialPumbilityRank)),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    [Trait("Verifies", "RATING-010")]
    [Trait("Verifies", "RANKINGS-018")]
    public async Task APoolBelowTheBoardIsNotRankedAtAll()
    {
        // Outside the top N is not a seat at N+1, and a player who was never on the board
        // has nothing to have improved.
        var userId = Guid.NewGuid();
        var stats = StatsMockWithRank(userId, null);
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(Array.Empty<Chart>()),
            scores: ScoresMockReturning(userId, Array.Empty<RecordedPhoenixScore>()),
            stats: stats, milestones: milestones,
            officialBoards: BoardMockReturning(900, 800, 700));

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, userId,
            It.Is<PlayerStatsRecord>(r => r.EstimatedPumbilityRank == null), It.IsAny<CancellationToken>()),
            Times.Once);
        milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.OfficialPumbilityRank)),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AnUnreachableBoardLeavesTheStatsAlone()
    {
        var userId = Guid.NewGuid();
        var stats = StatsMockWithRank(userId, 40);
        var boards = new Mock<IOfficialPlacementReader>();
        boards.Setup(b => b.GetPumbilityBoard(It.IsAny<MixEnum>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("mirror unavailable"));
        var saga = BuildSaga(
            charts: ChartsMockReturning(Array.Empty<Chart>()),
            scores: ScoresMockReturning(userId, Array.Empty<RecordedPhoenixScore>()),
            stats: stats, officialBoards: boards);

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, userId, It.IsAny<PlayerStatsRecord>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static Mock<IPlayerStatsRepository> StatsMockWithRank(Guid userId, int? storedRank)
    {
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(userId, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 1, 1, 1,
                EstimatedPumbilityRank: storedRank));
        return stats;
    }

    private static Mock<IOfficialPlacementReader> BoardMockReturning(params decimal[] descendingValues)
    {
        var boards = new Mock<IOfficialPlacementReader>();
        boards.Setup(b => b.GetPumbilityBoard(It.IsAny<MixEnum>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialBoardReading(Now, descendingValues));
        return boards;
    }

    [Fact]
    [Trait("Verifies", "RATING-011")]
    public async Task RecalculateStatsCommandDoesNotPublishRatingsImprovedWhenNothingImproves()
    {
        var userId = Guid.NewGuid();
        var stats = new Mock<IPlayerStatsRepository>();
        // Old stats already at high values — with no new scores, new stats are all 0,
        // so nothing exceeds old stats and no PlayerRatingsImprovedEvent should fire.
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(userId, TotalRating: 999999, HighestLevel: 25,
                ClearCount: 1000, CoOpRating: 999999, CoOpScore: 1000000, SkillRating: 999999, SkillScore: 1000000,
                SkillLevel: 25, SinglesRating: 999999, SinglesScore: 1000000, SinglesLevel: 25,
                DoublesRating: 999999, DoublesScore: 1000000, DoublesLevel: 25, CompetitiveLevel: 25,
                SinglesCompetitiveLevel: 25, DoublesCompetitiveLevel: 25));
        var bus = new Mock<IBus>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(Array.Empty<Chart>()),
            scores: ScoresMockReturning(userId, Array.Empty<RecordedPhoenixScore>()),
            stats: stats, bus: bus);

        await saga.Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        bus.Verify(b => b.Publish(It.IsAny<PlayerRatingsImprovedEvent>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RecalculatePumbilityCommandUpdatesScoreStatsForGivenCharts()
    {
        var userId = Guid.NewGuid();
        var c1 = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var c2 = new ChartBuilder().WithType(ChartType.Single).WithLevel(17).Build();
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(MixEnum.Phoenix, It.IsAny<DifficultyLevel?>(),
                It.IsAny<ChartType?>(),
                It.Is<IEnumerable<Guid>>(ids => ids != null && ids.Contains(c1.Id) && ids.Contains(c2.Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { c1, c2 });
        var scores = new Mock<IScoreReader>();
        scores.Setup(s => s.GetPlayerScores(
                MixEnum.Phoenix,
                It.Is<IEnumerable<Guid>>(ids => ids.Contains(userId)),
                It.Is<IEnumerable<Guid>>(ids => ids.Contains(c1.Id) && ids.Contains(c2.Id)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new UserPhoenixScore(userId, c1.Id, Name.From("alice"), 950000, PhoenixPlate.SuperbGame, false),
                new UserPhoenixScore(userId, c2.Id, Name.From("alice"), 900000, PhoenixPlate.MarvelousGame, false)
            });
        var recordStats = new Mock<IPhoenixRecordStatsRepository>();
        var saga = BuildSaga(charts: charts, scores: scores, recordStats: recordStats);

        await saga.Handle(
            new RecalculatePumbilityCommand(userId, new[] { c1.Id, c2.Id }),
            CancellationToken.None);

        recordStats.Verify(s => s.UpdateScoreStats(MixEnum.Phoenix, userId,
            It.Is<IEnumerable<PhoenixRecordStats>>(stats =>
                stats.Count() == 2 && stats.Any(p => p.ChartId == c1.Id) && stats.Any(p => p.ChartId == c2.Id)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RATING-002")]
    public async Task CaptureSessionStatsRecalculatesStatsAndPumbilityAndReturnsTheHarvest()
    {
        // The session-snapshot rating step: one dispatch recalculates stats + Pumbility
        // record stats and hands the minted milestones + improver charts back to the
        // orchestrator for the card.
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var scores = ScoresMockReturning(userId, new[] { Score(single.Id, 950000) });
        scores.Setup(s => s.GetPlayerScores(
                MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<UserPhoenixScore>());
        var recordStats = new Mock<IPhoenixRecordStatsRepository>();
        var saga = BuildSaga(charts: ChartsMockReturning(new[] { single }),
            scores: scores, stats: stats, recordStats: recordStats);

        var result = await saga.Handle(
            new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Phoenix, new[] { single.Id }, sessionId),
            CancellationToken.None);

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, userId, It.IsAny<PlayerStatsRecord>(),
            It.IsAny<CancellationToken>()), Times.Once);
        recordStats.Verify(s => s.UpdateScoreStats(MixEnum.Phoenix, userId,
            It.IsAny<IEnumerable<PhoenixRecordStats>>(),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains(result.Milestones, m => m.Kind == MilestoneKind.PumbilityGain);
        Assert.Contains(single.Id, result.ImproverChartIds);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    public async Task CompetitiveMicroGainsUnderAHundredthAreNotMilestones()
    {
        // Revision-2 noise floor: the +0.002-style lines were the poster child of the
        // old message dump. (Pumbility still captures at any gain — even +1.)
        var userId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        var old = ZeroStats(userId) with
        {
            // Just under a hundredth below what one 950k S20 recomputes to.
            SinglesCompetitiveLevel = ScoringConfiguration.CalculateFungScore(single.Level, 950000) - 0.009,
            CompetitiveLevel = 0
        };
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(old);
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, milestones: milestones);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix, new[] { single.Id },
            Guid.NewGuid()), CancellationToken.None);

        milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Any(x => x.Kind == MilestoneKind.SinglesCompetitiveGain)),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    public async Task Phoenix2SessionsMintSinglesAndDoublesPumbilityMilestones()
    {
        // P2's title ladder gates on the per-type pools, so pool gains are milestones
        // there — alongside the total PUMBILITY gain.
        var userId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var dbl = new ChartBuilder().WithType(ChartType.Double).WithLevel(22).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single, dbl }, MixEnum.Phoenix2),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000), Score(dbl.Id, 960000) },
                MixEnum.Phoenix2),
            stats: stats, milestones: milestones);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix2, new[] { single.Id, dbl.Id },
            sessionId), CancellationToken.None);

        milestones.Verify(m => m.Append(MixEnum.Phoenix2, userId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Any(x => x.Kind == MilestoneKind.PumbilityGain && x.SessionId == sessionId)
                && w.Any(x => x.Kind == MilestoneKind.SinglesPumbilityGain)
                && w.Any(x => x.Kind == MilestoneKind.DoublesPumbilityGain)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RATING-006")]
    public async Task Phoenix2CoOpRatingSumsEveryCoOpChartAtEightyTimesGradePlusPlate()
    {
        // The CO-OP Rating is what the [CO-OP] title ladder gates on: every co-op chart's best
        // non-broken score at 80 × (grade + plate), summed — no top-50 cut, and never a
        // PUMBILITY pool member (the merged/S/D pools stay at the two standard charts).
        var userId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var dbl = new ChartBuilder().WithType(ChartType.Double).WithLevel(22).Build();
        var duo = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build();
        var trio = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).Build();
        var walkoff = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single, dbl, duo, trio, walkoff }, MixEnum.Phoenix2),
            scores: ScoresMockReturning(userId, new[]
            {
                Score(single.Id, 950000), Score(dbl.Id, 960000),
                Score(duo.Id, 970000, plate: PhoenixPlate.RoughGame), // S RG: 116.00
                Score(trio.Id, 995000, plate: PhoenixPlate.UltimateGame), // SSS+ UG: 121.28, ×3 pays the same base
                Score(walkoff.Id, 990000, isBroken: true) // a stage break adds nothing
            }, MixEnum.Phoenix2),
            stats: stats);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix2), CancellationToken.None);

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, userId,
            // S20 AAA SG = Base(21) 235 × 1.418, D22 AAA+ SG = Base(22) 240 × 1.438.
            It.Is<PlayerStatsRecord>(r => Math.Abs(r.CoOpRating - (116.00 + 121.28)) < 0.005
                                          && Math.Abs(r.SkillRating - (333.23 + 345.12)) < 0.005),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    public async Task PhoenixSessionsNeverMintPerTypePumbilityMilestones()
    {
        // Phoenix stays total-only: its S/D ratings exist too, but pre-P2 sessions never
        // minted them and shouldn't start now.
        var userId = Guid.NewGuid();
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { single }),
            scores: ScoresMockReturning(userId, new[] { Score(single.Id, 950000) }),
            stats: stats, milestones: milestones);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix, new[] { single.Id },
            Guid.NewGuid()), CancellationToken.None);

        milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Any(x => x.Kind == MilestoneKind.SinglesPumbilityGain
                           || x.Kind == MilestoneKind.DoublesPumbilityGain)),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "RATING-003")]
    public async Task Phoenix2SkillRatingIsTheMergedTop50AcrossSinglesAndDoubles()
    {
        // Phoenix 2's official overall PUMBILITY is ONE merged top-50; each chart is
        // worth Base(level) x (grade + plate) — additive, with singles priced one level
        // up the base curve. All four charts carry the SG plate (+0.008) from the Score
        // helper.
        var userId = Guid.NewGuid();
        var s1 = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build(); // 995k SSS+ -> 235x1.508
        var s2 = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build(); // 970k S    -> 240x1.458
        var d1 = new ChartBuilder().WithType(ChartType.Double).WithLevel(24).Build(); // 950k AAA  -> 250x1.418
        var d2 = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build(); // 940k AA+  -> 245x1.398 (P2 AA+ floor)
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { s1, s2, d1, d2 }, MixEnum.Phoenix2),
            scores: ScoresMockReturning(userId, new[]
            {
                Score(s1.Id, 995000), Score(s2.Id, 970000),
                Score(d1.Id, 950000), Score(d2.Id, 940000)
            }, MixEnum.Phoenix2),
            stats: stats);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix2), CancellationToken.None);

        // Singles pool: 354.38 + 349.92 = 704.30; Doubles pool: 354.50 + 342.51 = 697.01. Only
        // four charts, so the merged top-50 holds all of them and Total is their sum here;
        // Phoenix2SkillRatingIsAMergedTop50NotTwoPoolsSummed covers where they diverge.
        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, userId,
            It.Is<PlayerStatsRecord>(p => Near(p.SinglesRating, 704.30) && Near(p.DoublesRating, 697.01)
                                          && Near(p.SkillRating, 704.30 + 697.01)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RATING-003")]
    public async Task Phoenix2SkillRatingIsAMergedTop50NotTwoPoolsSummed()
    {
        // 30 singles (level 23) outrate 30 doubles (level 20), all clean SG plays. Each
        // per-type pool holds all 30 of its type, but the overall top-50 keeps only 50 of
        // the 60 — the 30 singles plus the 20 best doubles — so Total < Singles + Doubles.
        var userId = Guid.NewGuid();
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var vs = scoring.GetScore(ChartType.Single, DifficultyLevel.From(23), PhoenixScore.From(995000),
            PhoenixPlate.SuperbGame);
        var vd = scoring.GetScore(ChartType.Double, DifficultyLevel.From(20), PhoenixScore.From(995000),
            PhoenixPlate.SuperbGame);
        Assert.True(vs > vd, "test setup: singles must outrate doubles so doubles are the ones dropped");

        var singleCharts = Enumerable.Range(0, 30)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(23).Build()).ToArray();
        var doubleCharts = Enumerable.Range(0, 30)
            .Select(_ => new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build()).ToArray();
        var allCharts = singleCharts.Concat(doubleCharts).ToArray();
        var allScores = allCharts.Select(c => Score(c.Id, 995000)).ToArray();

        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var saga = BuildSaga(
            charts: ChartsMockReturning(allCharts, MixEnum.Phoenix2),
            scores: ScoresMockReturning(userId, allScores, MixEnum.Phoenix2),
            stats: stats);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix2), CancellationToken.None);

        // Accumulate the doubles exactly as production's LINQ Sum does (order matters; nothing
        // rounds on either side any more).
        var expectedSingles = Enumerable.Repeat(vs, 30).Sum();
        var expectedDoubles = Enumerable.Repeat(vd, 30).Sum();
        var expectedTotal = Enumerable.Repeat(vs, 30).Concat(Enumerable.Repeat(vd, 20)).Sum();
        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, userId,
            It.Is<PlayerStatsRecord>(p => Near(p.SinglesRating, expectedSingles)
                                          && Near(p.DoublesRating, expectedDoubles)
                                          && Near(p.SkillRating, expectedTotal)
                                          && p.SkillRating < p.SinglesRating + p.DoublesRating
                                          && p.SkillRating > p.SinglesRating),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "RATING-005")]
    public async Task Phoenix2BrokenPlaysNeverEnterThePools()
    {
        // A broken 995k would top the singles pool if counted; Phoenix 2 excludes it, so
        // the pool is only the clean 920k AA (P2 AA floor; singles price one level up:
        // 235 x (1.36 + 0.008) = 321.48).
        var userId = Guid.NewGuid();
        var broken = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var clean = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { broken, clean }, MixEnum.Phoenix2),
            scores: ScoresMockReturning(userId, new[]
            {
                Score(broken.Id, 995000, isBroken: true),
                Score(clean.Id, 920000)
            }, MixEnum.Phoenix2),
            stats: stats);

        await saga.Handle(new RecalculateStatsCommand(userId, MixEnum.Phoenix2), CancellationToken.None);

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, userId,
            It.Is<PlayerStatsRecord>(p => Near(p.SinglesRating, 321.48) && Near(p.SkillRating, 321.48)
                                          && p.DoublesRating == 0),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Phoenix2Top50OrdersByPlateWhenScoresTie()
    {
        // Same chart level, same score — the better plate outranks on Phoenix 2 (plates
        // are priced into the formula there, unlike Phoenix).
        var userId = Guid.NewGuid();
        var rough = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ultimate = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { rough, ultimate }, MixEnum.Phoenix2),
            scores: ScoresMockReturning(userId, new[]
            {
                Score(rough.Id, 970000, plate: PhoenixPlate.RoughGame),
                Score(ultimate.Id, 970000, plate: PhoenixPlate.UltimateGame)
            }, MixEnum.Phoenix2));

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(userId, ChartType: null, Mix: MixEnum.Phoenix2),
            CancellationToken.None)).ToArray();

        Assert.Equal(ultimate.Id, result[0].ChartId);
        Assert.Equal(rough.Id, result[1].ChartId);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    public async Task Top50ForPlayerLeavesOutBrokenRuns(MixEnum mix)
    {
        // Both mixes, because the two get it wrong differently when the filter is missing:
        // Phoenix 2 zeroes a stage break and Phoenix rates it as though it passed. Either way
        // the run occupies a pool slot it has not earned.
        var userId = Guid.NewGuid();
        var passed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var broke = new ChartBuilder().WithType(ChartType.Single).WithLevel(23).Build();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { passed, broke }, mix),
            scores: ScoresMockReturning(userId, new[]
            {
                Score(passed.Id, 900000),
                Score(broke.Id, 985000, isBroken: true)
            }, mix));

        var result = (await saga.Handle(
            new GetTop50ForPlayerQuery(userId, ChartType: null, Mix: mix),
            CancellationToken.None)).ToArray();

        Assert.Equal(new[] { passed.Id }, result.Select(r => r.ChartId));
    }

    [Fact]
    [Trait("Verifies", "RATING-005")]
    public async Task Top50CompetitiveLeavesOutBrokenRuns()
    {
        // A deep partial on a chart well above the player's level would otherwise farm
        // competitive level without ever passing it.
        var userId = Guid.NewGuid();
        var passed = new ChartBuilder().WithType(ChartType.Single).WithLevel(18).Build();
        var broke = new ChartBuilder().WithType(ChartType.Single).WithLevel(25).Build();
        var saga = BuildSaga(
            charts: ChartsMockReturning(new[] { passed, broke }),
            scores: ScoresMockReturning(userId, new[]
            {
                Score(passed.Id, 900000),
                Score(broke.Id, 950000, isBroken: true)
            }));

        var result = (await saga.Handle(
            new GetTop50CompetitiveQuery(userId, ChartType: null),
            CancellationToken.None)).ToArray();

        Assert.Equal(new[] { passed.Id }, result.Select(r => r.ChartId));
    }

    [Fact]
    [Trait("Verifies", "RATING-013")]
    public async Task TheSeasonPassPricesTheSeasonsPoolIntoTheSeasonsRowAndSaysNothing()
    {
        // The same arithmetic a second time over a different pool (docs/design/seasons.md §4.2):
        // the season's row gets the season's numbers, the all-time row is untouched, and the pass
        // is quiet — no milestone, no event, no announcement of any kind (D18).
        var userId = Guid.NewGuid();
        var season = SeasonId.From(2026, 4);
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var scores = ScoresMockReturning(userId, new[] { Score(chart.Id, 985_000) }, season,
            new[] { Score(chart.Id, 900_000) });
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, season, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var bus = new Mock<IBus>();
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(scores, ChartsMockReturning(new[] { chart }), stats, bus, milestones: milestones);

        await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Phoenix,
            new[] { chart.Id }, null, null, season), CancellationToken.None);

        // Written to the season's row, and TOTAL PUMBILITY is the season's whole pool summed.
        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, userId,
            It.Is<PlayerStatsRecord>(r => r.TotalPumbility > 0), season, It.IsAny<CancellationToken>()), Times.Once);
        stats.Verify(s => s.SaveStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<PlayerStatsRecord>(),
            It.IsAny<CancellationToken>()), Times.Never);
        bus.VerifyNoOtherCalls();
        milestones.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TheAllTimeRowCarriesNoTotalPumbility()
    {
        // TotalRating is already the lifetime sum, and a lifetime is not a board anyone climbs.
        var userId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        var saga = BuildSaga(ScoresMockReturning(userId, new[] { Score(chart.Id, 985_000) }),
            ChartsMockReturning(new[] { chart }), stats);

        await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Phoenix,
            new[] { chart.Id }, null), CancellationToken.None);

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, userId,
            It.Is<PlayerStatsRecord>(r => r.TotalPumbility == 0), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SEASON-009")]
    public async Task TheNightlyRollupRePricesEveryOpenSeasonAndNeverASealedOne()
    {
        // The electorate is who holds a seasonal BEST, not who already has a season stats row: a
        // player whose import-time pass failed has bests and no row, and is exactly who this is for.
        var alice = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var running = SeasonId.From(2026, 4);
        var ended = SeasonId.From(2026, 3);
        var old = SeasonId.From(2026, 2);
        var scores = ScoresMockReturning(alice, Array.Empty<RecordedPhoenixScore>());
        scores.Setup(s => s.GetUsersWithRecords(MixEnum.Phoenix2, It.IsAny<SeasonId>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { alice });
        scores.Setup(s => s.GetBestScores(MixEnum.Phoenix2, alice, It.IsAny<SeasonId>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Score(chart.Id, 950_000) });
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, alice, It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(alice));
        var saga = BuildSaga(scores, ChartsMockReturning(new[] { chart }, MixEnum.Phoenix2), stats,
            seasons: FakeSeasons.WithSealed(new[] { running, ended, old }, new[] { old }));

        await saga.Consume(ConsumeOf(new RollupSeasonStatsCommand()));

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, alice, It.IsAny<PlayerStatsRecord>(), running,
            It.IsAny<CancellationToken>()), Times.Once);
        // An ended season the roll has not stamped yet — what a backfill leaves behind (D37) —
        // is still priced. Only the seal stops the rollup.
        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, alice, It.IsAny<PlayerStatsRecord>(), ended,
            It.IsAny<CancellationToken>()), Times.Once);
        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, alice, It.IsAny<PlayerStatsRecord>(), old,
            It.IsAny<CancellationToken>()), Times.Never);
        // Phoenix 1 has no seasons and never will.
        stats.Verify(s => s.SaveStats(MixEnum.Phoenix, It.IsAny<Guid>(), It.IsAny<PlayerStatsRecord>(),
            It.IsAny<SeasonId>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SEASON-009")]
    public async Task OnePlayersFailureDoesNotCostTheRestOfTheRollup()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var running = SeasonId.From(2026, 4);
        var scores = ScoresMockReturning(alice, Array.Empty<RecordedPhoenixScore>());
        scores.Setup(s => s.GetUsersWithRecords(MixEnum.Phoenix2, running, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { alice, bob });
        scores.Setup(s => s.GetBestScores(MixEnum.Phoenix2, alice, running, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("unresolvable"));
        scores.Setup(s => s.GetBestScores(MixEnum.Phoenix2, bob, running, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Score(chart.Id, 950_000) });
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(MixEnum.Phoenix2, It.IsAny<Guid>(), running, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(bob));
        var saga = BuildSaga(scores, ChartsMockReturning(new[] { chart }, MixEnum.Phoenix2), stats,
            seasons: FakeSeasons.Of(running));

        await saga.Consume(ConsumeOf(new RollupSeasonStatsCommand()));

        stats.Verify(s => s.SaveStats(MixEnum.Phoenix2, bob, It.IsAny<PlayerStatsRecord>(), running,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ConsumeContext<T> ConsumeOf<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    [Fact]
    public async Task RecalculatingPumbilityOnAMixWithoutAFormulaReadsAndWritesNothing()
    {
        var stats = new Mock<IPlayerStatsRepository>();
        var scores = new Mock<IScoreReader>();
        var saga = BuildSaga(scores: scores, stats: stats);

        // PumbilityScoring throws for such a mix, so the handler must stop before asking.
        await saga.Handle(new RecalculatePumbilityCommand(Guid.NewGuid(), Array.Empty<Guid>(), MixEnum.XX),
            CancellationToken.None);

        scores.VerifyNoOtherCalls();
        stats.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "RATING-001")]
    public async Task RecalculatingStatsOnAMixWithoutAFormulaReadsAndWritesNothing()
    {
        var stats = new Mock<IPlayerStatsRepository>();
        var scores = new Mock<IScoreReader>();
        var saga = BuildSaga(scores: scores, stats: stats);

        await saga.Handle(new RecalculateStatsCommand(Guid.NewGuid(), MixEnum.XX, Array.Empty<Guid>(), null),
            CancellationToken.None);

        scores.VerifyNoOtherCalls();
        stats.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "RATING-003")]
    public async Task ARiseSessionPricesItsHalfDoublesIntoTheDoublesPoolBesideItsCompetitiveLevel()
    {
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var halfDouble = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise)
            .Build();
        var userId = Guid.NewGuid();
        var officialBoards = new Mock<IOfficialPlacementReader>();
        var recordStats = new Mock<IPhoenixRecordStatsRepository>();
        PlayerStatsRecord? saved = null;
        var saga = BuildSaga(charts: ChartsMockReturning(new[] { single, halfDouble }, MixEnum.Rise),
            scores: ScoresMockReturning(userId,
                new[] { Score(single.Id, 990000), Score(halfDouble.Id, 982500) }, MixEnum.Rise),
            stats: CapturingStats(userId, r => saved = r), officialBoards: officialBoards,
            recordStats: recordStats);

        var result = await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Rise,
            new[] { single.Id, halfDouble.Id }, Guid.NewGuid()), CancellationToken.None);

        // Phoenix 2's formula, with the half-double priced as a Phoenix 2 Double at its printed level.
        var phoenix2 = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var singleValue = phoenix2.GetScore(ChartType.Single, DifficultyLevel.From(20), PhoenixScore.From(990000),
            PhoenixPlate.SuperbGame, false);
        var halfDoubleValue = phoenix2.GetScore(ChartType.Double, DifficultyLevel.From(20),
            PhoenixScore.From(982500), PhoenixPlate.SuperbGame, false);
        Assert.NotNull(saved);
        Assert.True(Near(saved!.SinglesRating, singleValue));
        Assert.True(Near(saved.DoublesRating, halfDoubleValue));
        Assert.True(Near(saved.SkillRating, singleValue + halfDoubleValue));
        Assert.Equal(2, saved.ClearCount);
        Assert.True(Near(saved.SinglesCompetitiveLevel, 20 + 25000 / 17500.0));
        // The half-doubles are RISE's doubles.
        Assert.True(Near(saved.DoublesCompetitiveLevel, 21));
        Assert.Contains(result.Milestones, m => m.Kind == MilestoneKind.SinglesCompetitiveGain);
        Assert.Contains(result.Milestones, m => m.Kind == MilestoneKind.DoublesCompetitiveGain);
        Assert.Contains(result.Milestones, m => m.Kind == MilestoneKind.SinglesPumbilityGain);
        Assert.Contains(result.Milestones, m => m.Kind == MilestoneKind.DoublesPumbilityGain);
        Assert.Contains(halfDouble.Id, result.ImproverChartIds);
        // No official board to place a RISE pool on.
        officialBoards.VerifyNoOtherCalls();
        recordStats.Verify(r => r.UpdateScoreStats(MixEnum.Rise, userId, It.IsAny<IEnumerable<PhoenixRecordStats>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    public async Task ARisePlayersFirstPumbilityCardReadsFromZeroWhateverTheStoredNumberSays()
    {
        var (saga, userId, chartIds, milestones, stored) = RiseDebutSaga(hasAnnouncedPumbility: false);

        var result = await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Rise, chartIds,
            Guid.NewGuid()), CancellationToken.None);

        // A quiet re-price already stored the pool, but nothing the player saw ever said it.
        var total = Assert.Single(result.Milestones, m => m.Kind == MilestoneKind.PumbilityGain);
        Assert.Equal(0, total.OldValue);
        Assert.True(Near(total.NewValue!.Value, stored.SkillRating));
        Assert.Equal(0, Assert.Single(result.Milestones, m => m.Kind == MilestoneKind.SinglesPumbilityGain).OldValue);
        Assert.Equal(0, Assert.Single(result.Milestones, m => m.Kind == MilestoneKind.DoublesPumbilityGain).OldValue);
        milestones.Verify(m => m.HasMilestone(MixEnum.Rise, userId, MilestoneKind.PumbilityGain,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    public async Task ARisePlayerAlreadyAnnouncedMeasuresAgainstTheStoredNumber()
    {
        var (saga, userId, chartIds, _, _) = RiseDebutSaga(hasAnnouncedPumbility: true);

        var result = await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Rise, chartIds,
            Guid.NewGuid()), CancellationToken.None);

        Assert.DoesNotContain(result.Milestones, m => m.Kind is MilestoneKind.PumbilityGain
            or MilestoneKind.SinglesPumbilityGain or MilestoneKind.DoublesPumbilityGain);
    }

    [Fact]
    [Trait("Verifies", "HILITE-016")]
    public async Task AMixWithAnOfficialSiteNeverReadsItsPumbilityFromZero()
    {
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Phoenix2).Build();
        var userId = Guid.NewGuid();
        var scores = new[] { Score(single.Id, 990000) };
        var value = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false).GetScore(ChartType.Single,
            DifficultyLevel.From(20), PhoenixScore.From(990000), PhoenixPlate.SuperbGame, false);
        var milestones = new Mock<IPlayerMilestoneRepository>();
        var saga = BuildSaga(charts: ChartsMockReturning(new[] { single }, MixEnum.Phoenix2),
            scores: ScoresMockReturning(userId, scores, MixEnum.Phoenix2),
            stats: StoredStats(userId, ZeroStats(userId) with
            {
                SkillRating = value, SinglesRating = value, ClearCount = 1, HighestLevel = 20,
                SinglesCompetitiveLevel = 20 + 25000 / 17500.0, CompetitiveLevel = 20 + 25000 / 17500.0
            }),
            milestones: milestones);

        var result = await saga.Handle(new PlayerRatingSaga.CaptureSessionStats(userId, MixEnum.Phoenix2,
            new[] { single.Id }, Guid.NewGuid()), CancellationToken.None);

        Assert.DoesNotContain(result.Milestones, m => m.Kind == MilestoneKind.PumbilityGain);
        milestones.Verify(m => m.HasMilestone(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<MilestoneKind>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    ///     A RISE player whose stored row already holds the pool their scores price at — what a
    ///     quiet re-price leaves behind — with the milestone table saying whether PUMBILITY was
    ///     ever announced to them on the mix.
    /// </summary>
    private static (PlayerRatingSaga Saga, Guid UserId, Guid[] ChartIds, Mock<IPlayerMilestoneRepository> Milestones,
        PlayerStatsRecord Stored) RiseDebutSaga(bool hasAnnouncedPumbility)
    {
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var halfDouble = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise)
            .Build();
        var userId = Guid.NewGuid();
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Rise, false);
        var singleValue = scoring.GetScore(ChartType.Single, DifficultyLevel.From(20), PhoenixScore.From(990000),
            PhoenixPlate.SuperbGame, false);
        var halfDoubleValue = scoring.GetScore(ChartType.HalfDouble, DifficultyLevel.From(20),
            PhoenixScore.From(982500), PhoenixPlate.SuperbGame, false);
        var stored = ZeroStats(userId) with
        {
            SkillRating = singleValue + halfDoubleValue, SinglesRating = singleValue, DoublesRating = halfDoubleValue,
            ClearCount = 2, HighestLevel = 20, CompetitiveLevel = 21, SinglesCompetitiveLevel = 21,
            DoublesCompetitiveLevel = 21
        };
        var milestones = new Mock<IPlayerMilestoneRepository>();
        milestones.Setup(m => m.HasMilestone(MixEnum.Rise, userId, MilestoneKind.PumbilityGain,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(hasAnnouncedPumbility);
        var saga = BuildSaga(charts: ChartsMockReturning(new[] { single, halfDouble }, MixEnum.Rise),
            scores: ScoresMockReturning(userId,
                new[] { Score(single.Id, 990000), Score(halfDouble.Id, 982500) }, MixEnum.Rise),
            stats: StoredStats(userId, stored), milestones: milestones);
        return (saga, userId, new[] { single.Id, halfDouble.Id }, milestones, stored);
    }

    private static Mock<IPlayerStatsRepository> StoredStats(Guid userId, PlayerStatsRecord stored)
    {
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(stored);
        return stats;
    }

    private static PlayerRatingSaga BuildSaga(
        Mock<IScoreReader>? scores = null,
        Mock<IChartRepository>? charts = null,
        Mock<IPlayerStatsRepository>? stats = null,
        Mock<IBus>? bus = null,
        Mock<IMediator>? mediator = null,
        Mock<IPhoenixRecordStatsRepository>? recordStats = null,
        Mock<IScoreHighlightRepository>? highlights = null,
        Mock<IPlayerMilestoneRepository>? milestones = null,
        Mock<IOfficialPlacementReader>? officialBoards = null,
        Mock<ISeasonReader>? seasons = null)
    {
        scores ??= new Mock<IScoreReader>();
        charts ??= new Mock<IChartRepository>();
        stats ??= new Mock<IPlayerStatsRepository>();
        bus ??= new Mock<IBus>();
        mediator ??= new Mock<IMediator>();
        recordStats ??= new Mock<IPhoenixRecordStatsRepository>();
        highlights ??= new Mock<IScoreHighlightRepository>();
        milestones ??= new Mock<IPlayerMilestoneRepository>();
        officialBoards ??= new Mock<IOfficialPlacementReader>();
        seasons ??= FakeSeasons.None();
        return new PlayerRatingSaga(scores.Object, recordStats.Object, charts.Object, stats.Object,
            highlights.Object, milestones.Object, FakeDateTime.At(Now).Object, bus.Object, mediator.Object,
            officialBoards.Object, seasons.Object, NullLogger<PlayerRatingSaga>.Instance);
    }

    private static Mock<IChartRepository> ChartsMockReturning(IEnumerable<Chart> result,
        MixEnum mix = MixEnum.Phoenix)
    {
        var m = new Mock<IChartRepository>();
        m.Setup(c => c.GetCharts(mix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        // A season prices the same charts through its own overlay; flat until slice 4 writes one.
        m.Setup(c => c.GetCharts(mix, It.IsAny<SeasonId>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return m;
    }

    [Fact]
    [Trait("Verifies", "RATING-005")]
    [Trait("Verifies", "RATING-007")]
    public async Task RecalculateStatsIgnoresBrokenScoresEverywhere()
    {
        // A walkoff must not move any stat: competitive level (partial scores deflate small
        // accounts and deep partials on overrated charts would farm it), co-op rating (the
        // plate-blind Phoenix formula would happily rate a broken co-op), or total rating.
        // The stats computed with and without broken rows must be identical.
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var hardSingle = new ChartBuilder().WithType(ChartType.Single).WithLevel(24).Build();
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).Build();
        var chartsMock = ChartsMockReturning(new[] { single, hardSingle, coOp });
        var userId = Guid.NewGuid();
        var passesOnly = new[] { Score(single.Id, 950000) };
        var withBroken = new[]
        {
            Score(single.Id, 950000),
            Score(hardSingle.Id, 900000, isBroken: true),
            Score(coOp.Id, 990000, isBroken: true)
        };
        PlayerStatsRecord? cleanStats = null;
        PlayerStatsRecord? dirtyStats = null;

        await BuildSaga(charts: chartsMock, scores: ScoresMockReturning(userId, passesOnly),
                stats: CapturingStats(userId, r => cleanStats = r))
            .Handle(new RecalculateStatsCommand(userId), CancellationToken.None);
        await BuildSaga(charts: chartsMock, scores: ScoresMockReturning(userId, withBroken),
                stats: CapturingStats(userId, r => dirtyStats = r))
            .Handle(new RecalculateStatsCommand(userId), CancellationToken.None);

        Assert.NotNull(cleanStats);
        Assert.Equal(cleanStats, dirtyStats);
    }

    private static Mock<IPlayerStatsRepository> CapturingStats(Guid userId, Action<PlayerStatsRecord> capture)
    {
        var stats = new Mock<IPlayerStatsRepository>();
        stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ZeroStats(userId));
        stats.Setup(s => s.SaveStats(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<PlayerStatsRecord>(),
                It.IsAny<CancellationToken>()))
            .Callback<MixEnum, Guid, PlayerStatsRecord, CancellationToken>((_, _, record, _) => capture(record))
            .Returns(Task.CompletedTask);
        return stats;
    }

    private static Mock<IScoreReader> ScoresMockReturning(Guid userId,
        IEnumerable<RecordedPhoenixScore> result, MixEnum mix = MixEnum.Phoenix)
    {
        var m = new Mock<IScoreReader>();
        m.Setup(s => s.GetBestScores(mix, userId, It.IsAny<CancellationToken>())).ReturnsAsync(result);
        m.Setup(s => s.GetBestScores(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return m;
    }

    /// <summary>A reader whose all-time and seasonal pools differ, so a pass can be told apart.</summary>
    private static Mock<IScoreReader> ScoresMockReturning(Guid userId, IEnumerable<RecordedPhoenixScore> allTime,
        SeasonId season, IEnumerable<RecordedPhoenixScore> seasonal, MixEnum mix = MixEnum.Phoenix)
    {
        var m = ScoresMockReturning(userId, allTime, mix);
        m.Setup(s => s.GetBestScores(mix, It.IsAny<Guid>(), season, It.IsAny<CancellationToken>()))
            .ReturnsAsync(seasonal);
        return m;
    }

    private static RecordedPhoenixScore Score(Guid chartId, int score, bool isBroken = false,
        PhoenixPlate plate = PhoenixPlate.SuperbGame) =>
        new(chartId, score, plate, isBroken,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    /// <summary>
    ///     Pool expectations match to the cent, not bit-for-bit. Nothing rounds these any more, and
    ///     two sums that reach the same value by different accumulation orders are not identical
    ///     doubles — an == here fails on the last mantissa bit and says nothing useful.
    /// </summary>
    private static bool Near(double actual, double expected)
    {
        return Math.Abs(actual - expected) < 0.005;
    }

    private static PlayerStatsRecord ZeroStats(Guid userId) =>
        new(userId, TotalRating: 0, HighestLevel: 1, ClearCount: 0, CoOpRating: 0, CoOpScore: 0,
            SkillRating: 0, SkillScore: 0, SkillLevel: 0, SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0,
            DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0, CompetitiveLevel: 0,
            SinglesCompetitiveLevel: 0, DoublesCompetitiveLevel: 0);

    private static ConsumeContext<T> BuildContext<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }
}
