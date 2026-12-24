using MassTransit;
using Moq;
using ScoreTracker.ChartIntelligence.Contracts.Messages;
using ScoreTracker.Leaderboards.Contracts.Messages;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts.Messages;
using ScoreTracker.Web.HostedServices;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecurringJobRunnerTests
{
    private static readonly MixEnum[] BoardMixes =
        { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade };

    [Fact]
    [Trait("Verifies", "WEEKLY-002")]
    public async Task TheWeeklyRunRotatesEveryMixThatRunsABoard()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishUpdateWeeklyCharts();

        foreach (var mix in BoardMixes)
            bus.Verify(b => b.Publish(It.Is<RotateWeeklyChartsCommand>(c => c.Mix == mix),
                It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(It.IsAny<RotateWeeklyChartsCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(BoardMixes.Length));
    }

    [Fact]
    [Trait("Verifies", "DAILY-002")]
    public async Task TheDailyRunRotatesEveryMixThatRunsABoard()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishRotateDailyStep();

        foreach (var mix in BoardMixes)
            bus.Verify(b => b.Publish(It.Is<RotateDailyStepCommand>(c => c.Mix == mix),
                It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(It.IsAny<RotateDailyStepCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(BoardMixes.Length));
    }

    [Fact]
    [Trait("Verifies", "SUPPL-013")]
    public async Task TheHourlyRunLooksAtBothMixesThatMirrorTheOfficialBoards()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishFinishSupplementedRollUp();

        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })
            bus.Verify(b => b.Publish(It.Is<FinishSupplementedRollUpCommand>(c => c.Mix == mix),
                It.IsAny<CancellationToken>()), Times.Once);
        bus.Verify(b => b.Publish(It.IsAny<FinishSupplementedRollUpCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "WELCOME-016")]
    public async Task TheScoreCountIsAskedForOnce()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishCountScores();

        bus.Verify(b => b.Publish(It.IsAny<CountScoresCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-024")]
    public async Task TheCalculatorsScoresAreMeasuredForBothMixesEachByItself()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishMeasureCalculatorScores();

        foreach (var mix in new[] { MixEnum.Phoenix2, MixEnum.Phoenix })
            bus.Verify(b => b.Publish(new MeasureCalculatorScoresCommand(mix), It.IsAny<CancellationToken>()),
                Times.Once);
        bus.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task TheNightlyRunAsksForEveryonesNumbersOnce()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishRebuildLeaderboards();

        bus.Verify(b => b.Publish(It.IsAny<RebuildLeaderboardsCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task TheDailyRunAsksForEverybodysRecapsOnce()
    {
        var bus = new Mock<IBus>();

        await new RecurringJobRunner(bus.Object).PublishRebuildRecaps();

        bus.Verify(b => b.Publish(It.IsAny<RebuildRecapsCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CTIER-008")]
    public async Task TheNightlyScoresRunRebuildsPhoenixPhoenix2AndRiseAlone()
    {
        var bus = new Mock<IBus>();
        var rebuilt = new List<MixEnum>();
        bus.Setup(b => b.Publish(It.IsAny<ProcessScoresTiersListCommand>(), It.IsAny<CancellationToken>()))
            .Callback<ProcessScoresTiersListCommand, CancellationToken>((c, _) => rebuilt.Add(c.Mix))
            .Returns(Task.CompletedTask);

        await new RecurringJobRunner(bus.Object).PublishProcessScoresTiersList();

        Assert.Equal(new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise }, rebuilt);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-002")]
    public async Task TheNightlyScoringLevelRunMeasuresPhoenixAndPhoenix2Alone()
    {
        var bus = new Mock<IBus>();
        var measured = new List<MixEnum>();
        bus.Setup(b => b.Publish(It.IsAny<RecalculateScoringDifficultyCommand>(), It.IsAny<CancellationToken>()))
            .Callback<RecalculateScoringDifficultyCommand, CancellationToken>((c, _) => measured.Add(c.Mix))
            .Returns(Task.CompletedTask);

        await new RecurringJobRunner(bus.Object).PublishCalculateScoringDifficulty();

        Assert.Equal(new[] { MixEnum.Phoenix, MixEnum.Phoenix2 }, measured);
    }
}
