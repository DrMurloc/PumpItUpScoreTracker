using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IChallengeEntryReader
{
    Task<IReadOnlyList<WeekEntry>> GetWeeklyEntries(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DayEntry>> GetDailyEntries(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken = default);

    Task<FirstBoards> GetFirstBoards(MixEnum mix, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WeeklyBoardChart>> GetWeeklyCharts(MixEnum mix, CancellationToken cancellationToken = default);
}
