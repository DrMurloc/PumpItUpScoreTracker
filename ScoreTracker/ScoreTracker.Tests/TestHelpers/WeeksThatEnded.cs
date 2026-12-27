using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Tests.TestHelpers;

internal static class WeeksThatEnded
{
    public static void HasFinished(this Mock<IWeeklyTournamentRepository> weeks, MixEnum mix, params (DateTimeOffset On, WeeklyTournamentEntry[] Entries)[] finished)
    {
        weeks.Setup(each => each.GetPastDates(mix, It.IsAny<CancellationToken>())).ReturnsAsync(finished.Select(week => week.On).ToArray());
        weeks.Setup(each => each.GetPastEntriesByWeek(mix, It.IsAny<IReadOnlyCollection<DateTimeOffset>>(), It.IsAny<CancellationToken>())).ReturnsAsync((MixEnum _, IReadOnlyCollection<DateTimeOffset> dates, CancellationToken _) =>
            finished.Where(week => dates.Contains(week.On)).SelectMany(week => week.Entries.Select(entry => (week.On, Entry: entry))).ToLookup(each => each.On, each => each.Entry));
    }
}
