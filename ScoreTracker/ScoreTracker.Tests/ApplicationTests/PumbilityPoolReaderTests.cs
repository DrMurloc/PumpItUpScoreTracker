using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PumbilityPoolReaderTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "RATING-003")]
    public async Task TheCombinedPoolIsTheFiftyOfTheMixInEitherType(MixEnum mix)
    {
        var chartId = Guid.NewGuid();
        _mediator.Setup(m => m.Send(new GetTop50ForPlayerQuery(_userId, null, 50, mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new RecordedPhoenixScore(chartId, 990_000, null, false, DateTimeOffset.UnixEpoch)]);

        Assert.Equal([chartId],
            await new PumbilityPoolReader(_mediator.Object).GetChartsInPool(mix, _userId, CancellationToken.None));
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [Trait("Verifies", "PQL-009")]
    public async Task AMixWithoutPumbilityHasNoPoolAndIsNeverPriced(MixEnum mix)
    {
        Assert.Empty(
            await new PumbilityPoolReader(_mediator.Object).GetChartsInPool(mix, _userId, CancellationToken.None));
        _mediator.VerifyNoOtherCalls();
    }
}
