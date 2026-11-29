using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Domain;

internal interface IDailyStepRepository
{
    Task<DailyStepBoard?> GetCurrentChart(MixEnum mix, CancellationToken cancellationToken);
    Task RegisterDailyChart(MixEnum mix, DailyStepBoard board, CancellationToken cancellationToken);
    Task ClearBoard(MixEnum mix, CancellationToken cancellationToken);

    Task<IEnumerable<DailyStepEntry>> GetEntries(MixEnum mix, Guid? chartId,
        CancellationToken cancellationToken);

    Task SaveEntry(MixEnum mix, DailyStepEntry entry, CancellationToken cancellationToken);
    Task WriteHistories(MixEnum mix, IEnumerable<DailyStepPlacing> placings, CancellationToken cancellationToken);

    Task<IEnumerable<DailyStepHistoryRecord>> GetUserHistory(MixEnum mix, Guid userId, int take,
        CancellationToken cancellationToken);
}
