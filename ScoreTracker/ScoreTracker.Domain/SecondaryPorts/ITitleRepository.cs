using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface ITitleRepository
    {
        Task SaveTitles(MixEnum mix, Guid userId, IEnumerable<TitleAchievedRecord> acquiredTitles,
            CancellationToken cancellationToken);

        Task SetHighestDifficultyTitle(MixEnum mix, Guid userId, Name title, DifficultyLevel level,
            CancellationToken cancellationToken);

        Task<IEnumerable<TitleAchievedRecord>> GetCompletedTitles(MixEnum mix, Guid userId,
            CancellationToken cancellationToken);

        Task<DifficultyLevel> GetCurrentTitleLevel(MixEnum mix, Guid userId, CancellationToken cancellationToken);
        Task<IEnumerable<TitleAggregationRecord>> GetTitleAggregations(MixEnum mix, CancellationToken cancellationToken);

        Task<int> CountTitledUsers(MixEnum mix, CancellationToken cancellationToken);

        Task<IEnumerable<TitleAchievedRecord>> GetUsersWithTitle(MixEnum mix, Name title,
            CancellationToken cancellationToken);

        Task<IEnumerable<TitleAchievedRecord>> GetUsersWithTitles(MixEnum mix, IEnumerable<Name> titles,
            CancellationToken cancellationToken);

        Task<IEnumerable<Guid>> GetUserIdsOnHighestLevel(MixEnum mix, DifficultyLevel level,
            CancellationToken cancellationToken);

        Task<IEnumerable<Guid>> GetUserIdsWithHighestTitle(MixEnum mix, Name title,
            CancellationToken cancellationToken);

        Task<Name?> GetHighestTitle(MixEnum mix, Guid userId, CancellationToken cancellationToken);

        Task DeleteHighestTitle(MixEnum mix, Guid userId, CancellationToken cancellationToken);
    }
}
