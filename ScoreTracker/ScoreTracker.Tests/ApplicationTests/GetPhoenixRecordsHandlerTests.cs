using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.Application.Queries;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetPhoenixRecordsHandlerTests
{
    [Fact]
    public async Task ReturnsRecordedScoresForRequestedUser()
    {
        var userId = Guid.NewGuid();
        var scores = new List<RecordedPhoenixScore>();
        var reader = new Mock<IScoreReader>();
        reader.Setup(r => r.GetBestScores(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(scores);

        var handler = new GetPhoenixRecordsHandler(new Mock<IUserAccessService>().Object, reader.Object);
        var result = await handler.Handle(new GetPhoenixRecordsQuery(userId), CancellationToken.None);

        Assert.Same(scores, result);
    }

    [Fact]
    [Trait("Verifies", "GHOST-005")]
    public async Task AQueryThatAsksForGhostsReadsThemToo()
    {
        var userId = Guid.NewGuid();
        var scores = new List<RecordedPhoenixScore>();
        var reader = new Mock<IScoreReader>();
        reader.Setup(r => r.GetBestScoresWithGhosts(MixEnum.Rise, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(scores);

        var handler = new GetPhoenixRecordsHandler(new Mock<IUserAccessService>().Object, reader.Object);
        var result = await handler.Handle(new GetPhoenixRecordsQuery(userId, MixEnum.Rise, IncludeGhosts: true),
            CancellationToken.None);

        Assert.Same(scores, result);
    }
}
