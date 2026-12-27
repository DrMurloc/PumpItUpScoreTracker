using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.WeeklyChallenge.Domain;

internal interface IWeeklyHistoryRepository
{
    Task<IReadOnlyList<PlayerBoards.WeeklyChart>> GetFinishedWeeks(MixEnum mix, Guid userId,
        CancellationToken cancellationToken);
}
