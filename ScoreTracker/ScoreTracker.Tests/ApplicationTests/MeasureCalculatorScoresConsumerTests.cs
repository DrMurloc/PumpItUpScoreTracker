using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class MeasureCalculatorScoresConsumerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 3, 10, 0, TimeSpan.Zero);

    private readonly Mock<IScorePopulationRepository> _repository = new();
    private readonly Mock<ILogger<MeasureCalculatorScoresConsumer>> _logger = new();

    [Fact]
    [Trait("Verifies", "PSCALC-024")]
    public async Task OneReadOfAMixesBestsFillsBothSectionsAndIsKeptForThatMix()
    {
        var byLevel = new[] { new LevelScorePopulation(18, 100, 2, 10, 20, 30, 20, 10, 8) };
        _repository.Setup(r => r.ReadBests(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MixBests(byLevel, new[] { new JudgedBest(905_000, 950, 30, 10, 5, 5, 400) }));

        await Measure(MixEnum.Phoenix2);

        _repository.Verify(r => r.Keep(MixEnum.Phoenix2, It.Is<CalculatorScores>(s => s.Population == byLevel
                && s.Spreads.Single().Grade == PhoenixLetterGrade.APlus && s.Spreads.Single().Plays == 1),
            Now, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(new[]
        {
            (LogLevel.Information, "Calculator scores of Phoenix2 started"),
            (LogLevel.Information, "Calculator scores of Phoenix2 finished: 100 bests, 1 with their judgements")
        }, Logged());
    }

    [Fact]
    [Trait("Verifies", "PSCALC-024")]
    public async Task AMixThatFailsKeepsItsLastFiguresAndSaysSoWhileTheOtherIsMeasured()
    {
        _repository.Setup(r => r.ReadBests(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException());
        _repository.Setup(r => r.ReadBests(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MixBests(Array.Empty<LevelScorePopulation>(), Array.Empty<JudgedBest>()));

        await Assert.ThrowsAsync<TimeoutException>(() => Measure(MixEnum.Phoenix2));
        Assert.Equal((LogLevel.Error, "Calculator scores of Phoenix2 failed; the calculator keeps the last ones"),
            Logged().Last());
        await Measure(MixEnum.Phoenix);

        _repository.Verify(r => r.Keep(It.IsAny<MixEnum>(), It.IsAny<CalculatorScores>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.Keep(MixEnum.Phoenix, It.IsAny<CalculatorScores>(), Now,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private Task Measure(MixEnum mix)
    {
        var context = new Mock<ConsumeContext<MeasureCalculatorScoresCommand>>();
        context.SetupGet(c => c.Message).Returns(new MeasureCalculatorScoresCommand(mix));
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return new MeasureCalculatorScoresConsumer(_repository.Object, FakeDateTime.At(Now).Object, _logger.Object)
            .Consume(context.Object);
    }

    private IEnumerable<(LogLevel, string)> Logged() =>
        _logger.Invocations.Where(i => i.Method.Name == nameof(ILogger.Log))
            .Select(i => ((LogLevel)i.Arguments[0], i.Arguments[2].ToString()!));
}
