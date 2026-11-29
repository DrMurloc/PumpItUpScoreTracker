using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerFolderLevelsQuery
    (Guid UserId, MixEnum Mix = MixEnum.Phoenix) : IQuery<IEnumerable<FolderLevelRecord>>
{
}
