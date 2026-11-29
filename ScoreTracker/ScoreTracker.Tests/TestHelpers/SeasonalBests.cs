using System;
using System.Collections.Generic;
using System.Threading;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.Tests.TestHelpers;

internal static class SeasonalBests
{
    public static SeasonalBestWriter Inert(Mock<IPhoenixRecordRepository>? records = null)
    {
        var seasons = new Mock<ISeasonReader>();
        seasons.Setup(s => s.GetSeasons(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SeasonRecord>());
        return new SeasonalBestWriter((records ?? new Mock<IPhoenixRecordRepository>()).Object, seasons.Object,
            FakeDateTime.At(DateTimeOffset.UnixEpoch).Object);
    }

    public static SeasonalBestWriter Over(Mock<IPhoenixRecordRepository> records,
        IReadOnlyList<SeasonRecord> calendar, DateTimeOffset now)
    {
        var seasons = new Mock<ISeasonReader>();
        seasons.Setup(s => s.GetSeasons(It.IsAny<CancellationToken>())).ReturnsAsync(calendar);
        return new SeasonalBestWriter(records.Object, seasons.Object, FakeDateTime.At(now).Object);
    }
}
