using ScoreTracker.Domain.Models.Titles.Phoenix2;
using System;
using System.Collections.Generic;
using System.Threading;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Tests.TestHelpers;

internal static class NoBoard
{
    public static IOfficialPlacementReader Reader => Mock().Object;

    public static Mock<IOfficialPlacementReader> Mock()
    {
        var reader = new Mock<IOfficialPlacementReader>();
        reader.Setup(r => r.GetBoardPeers(It.IsAny<MixEnum>(), It.IsAny<ChartType>(), It.IsAny<double>(),
                It.IsAny<double>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardPeerGroupReading?)null);
        reader.Setup(r => r.GetBoardBand(It.IsAny<MixEnum>(), It.IsAny<PumbilityPool>(), It.IsAny<double>(),
                It.IsAny<double?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardPeerGroupReading?)null);
        reader.Setup(r => r.GetBoardScores(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
                It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<int>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<BoardScoreReading>());
        reader.Setup(r => r.GetChartRankings(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, OfficialChartRanking>());
        return reader;
    }
}
