using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Domain;

internal interface IPlayerFolderLevelRepository
{
    Task<IEnumerable<FolderLevelRecord>> GetFolderLevels(MixEnum mix, Guid userId,
        CancellationToken cancellationToken);

    Task Save(Guid userId, IEnumerable<FolderLevelRecord> levels, DateTimeOffset asOf,
        CancellationToken cancellationToken);

    Task<IEnumerable<FolderLevelRecord>> GetFolderLevels(MixEnum mix, Guid userId, SeasonId season,
        CancellationToken cancellationToken);

    Task Save(Guid userId, IEnumerable<FolderLevelRecord> levels, DateTimeOffset asOf, SeasonId season,
        CancellationToken cancellationToken);
}
