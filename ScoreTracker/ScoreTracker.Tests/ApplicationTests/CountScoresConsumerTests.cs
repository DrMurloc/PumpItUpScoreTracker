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
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class CountScoresConsumerTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 12, 18, 10, 0, TimeSpan.Zero);

    private readonly Mock<ILedgerStatsRepository> _stats = new();
    private readonly Mock<ILogger<CountScoresConsumer>> _logger = new();

    [Fact]
    [Trait("Verifies", "WELCOME-006")]
    [Trait("Verifies", "WELCOME-016")]
    public async Task ACountTakesThirtyDaysEndingTodayUtcAndIsKept()
    {
        var count = new LedgerCount(1_500_000, 17_000, new[] { new LedgerDayVolume(new DateOnly(2026, 7, 11), 400) });
        _stats.Setup(s => s.Count(new DateTimeOffset(2026, 6, 13, 0, 0, 0, TimeSpan.Zero), It.IsAny<CancellationToken>()))
            .ReturnsAsync(count);

        await Count();

        _stats.Verify(s => s.Keep(count, Now, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(new[]
        {
            (LogLevel.Information, "Score count started"),
            (LogLevel.Information, "Score count finished: 1517000 records and 400 plays in 1 days")
        }, Logged());
    }

    [Fact]
    [Trait("Verifies", "WELCOME-016")]
    public async Task ACountThatFailsLeavesTheLastOneAndSaysSo()
    {
        _stats.Setup(s => s.Count(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException());

        await Assert.ThrowsAsync<TimeoutException>(Count);

        _stats.Verify(s => s.Keep(It.IsAny<LedgerCount>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Equal((LogLevel.Error, "Score count failed; the Welcome page keeps the last one"), Logged().Last());
    }

    private Task Count()
    {
        var context = new Mock<ConsumeContext<CountScoresCommand>>();
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return new CountScoresConsumer(_stats.Object, FakeDateTime.At(Now).Object, _logger.Object)
            .Consume(context.Object);
    }

    private IEnumerable<(LogLevel, string)> Logged() =>
        _logger.Invocations.Where(i => i.Method.Name == nameof(ILogger.Log))
            .Select(i => ((LogLevel)i.Arguments[0], i.Arguments[2].ToString()!));
}
