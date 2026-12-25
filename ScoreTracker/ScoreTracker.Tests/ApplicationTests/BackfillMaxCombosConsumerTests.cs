using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts.Messages;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class BackfillMaxCombosConsumerTests
{
    private static readonly Guid Chart = Guid.NewGuid();
    private static readonly JudgementCounts Counts = new(900, 40, 5, 2, 3);
    private static readonly PhoenixScore Score = new ScoreScreen(900, 40, 5, 2, 3, 947).CalculatePhoenixScore;

    private readonly Mock<IMaxComboRepository> _combos = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<ILogger<BackfillMaxCombosConsumer>> _logger = new();

    [Fact]
    [Trait("Verifies", "HISTORY-015")]
    public async Task AMissingMaxComboIsSolvedOnTheRecordAndOnThePlay()
    {
        GivenNoteCount(MixEnum.Phoenix, 950);
        var record = Missing(MixEnum.Phoenix, isRecord: true);
        var play = Missing(MixEnum.Phoenix, isRecord: false);

        await Backfill(record, play);

        VerifyFilled(record, 947, Times.Once());
        VerifyFilled(play, 947, Times.Once());
    }

    [Fact]
    [Trait("Verifies", "HISTORY-015")]
    public async Task ACorrectedNoteCountIsSolvedOnTheNextPress()
    {
        var play = Missing(MixEnum.Phoenix, isRecord: false);
        GivenNoteCount(MixEnum.Phoenix, 1000);
        await Backfill(play);
        _combos.Verify(c => c.Fill(It.IsAny<MissingMaxCombo>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);

        GivenNoteCount(MixEnum.Phoenix, 950);
        await Backfill(play);

        VerifyFilled(play, 947, Times.Once());
    }

    [Fact]
    [Trait("Verifies", "HISTORY-015")]
    public async Task APassOnAChartWithNoCountIsSolvedAgainstItsOwnTotalAndABrokenRunIsNot()
    {
        var pass = Missing(MixEnum.Rise, isRecord: true);
        var broken = pass with { Id = Guid.NewGuid(), IsBroken = true };

        await Backfill(pass, broken);

        VerifyFilled(pass, 947, Times.Once());
        VerifyFilled(broken, 947, Times.Never());
    }

    [Fact]
    public async Task TheCatalogIsAskedOncePerChartHoweverManyPlaysItHas()
    {
        GivenNoteCount(MixEnum.Phoenix, 950);

        await Backfill(Missing(MixEnum.Phoenix, true), Missing(MixEnum.Phoenix, false), Missing(MixEnum.Phoenix, false));

        _charts.Verify(c => c.GetChart(MixEnum.Phoenix, Chart, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ARunSaysThatItStartedAndWhatItFilledIn()
    {
        GivenNoteCount(MixEnum.Phoenix2, 1000);

        await Backfill(Missing(MixEnum.Rise, true), Missing(MixEnum.Rise, false), Missing(MixEnum.Phoenix2, false));

        Assert.Equal(new[]
        {
            (LogLevel.Information, "Max combo backfill started"),
            (LogLevel.Information, "Max combo backfill finished: filled in Rise 2; 1 can't be solved")
        }, Logged());
    }

    [Fact]
    public async Task ARunThatFailsSaysSoAndWhatStays()
    {
        _combos.Setup(c => c.GetMissing(It.IsAny<CancellationToken>()))
            .Returns(OneAndThenAnError(Missing(MixEnum.Rise, true)));

        await Assert.ThrowsAsync<TimeoutException>(() => Consumer().Consume(Context()));

        Assert.Equal((LogLevel.Error, "Max combo backfill failed; what it filled in stays (Rise 1)"), Logged().Last());
    }

    private static MissingMaxCombo Missing(MixEnum mix, bool isRecord) =>
        new(Guid.NewGuid(), isRecord, Guid.NewGuid(), mix, Chart, Counts, Score, false);

    private void GivenNoteCount(MixEnum mix, int noteCount) =>
        _charts.Setup(c => c.GetChart(mix, Chart, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartBuilder().WithId(Chart).WithNoteCount(noteCount).Build());

    private BackfillMaxCombosConsumer Consumer() => new(_combos.Object, _charts.Object, _logger.Object);

    private Task Backfill(params MissingMaxCombo[] missing)
    {
        _combos.Setup(c => c.GetMissing(It.IsAny<CancellationToken>())).Returns(OneByOne(missing));
        return Consumer().Consume(Context());
    }

    private void VerifyFilled(MissingMaxCombo missing, int maxCombo, Times times) =>
        _combos.Verify(c => c.Fill(missing, maxCombo, It.IsAny<CancellationToken>()), times);

    private IEnumerable<(LogLevel, string)> Logged() =>
        _logger.Invocations.Where(i => i.Method.Name == nameof(ILogger.Log))
            .Select(i => ((LogLevel)i.Arguments[0], i.Arguments[2].ToString()!));

    private static async IAsyncEnumerable<MissingMaxCombo> OneByOne(params MissingMaxCombo[] missing)
    {
        foreach (var row in missing)
        {
            await Task.Yield();
            yield return row;
        }
    }

    private static async IAsyncEnumerable<MissingMaxCombo> OneAndThenAnError(MissingMaxCombo first)
    {
        await foreach (var row in OneByOne(first)) yield return row;
        throw new TimeoutException();
    }

    private static ConsumeContext<BackfillMaxCombosCommand> Context()
    {
        var context = new Mock<ConsumeContext<BackfillMaxCombosCommand>>();
        context.SetupGet(c => c.Message).Returns(new BackfillMaxCombosCommand());
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }
}
