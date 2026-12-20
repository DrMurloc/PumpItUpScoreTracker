using MediatR;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class FolderLevelSaga :
    IRequestHandler<GetPlayerFolderLevelsQuery, IEnumerable<FolderLevelRecord>>
{
    private readonly IPlayerFolderLevelRepository _folderLevels;

    public FolderLevelSaga(IPlayerFolderLevelRepository folderLevels)
    {
        _folderLevels = folderLevels;
    }

    public async Task<IEnumerable<FolderLevelRecord>> Handle(GetPlayerFolderLevelsQuery request,
        CancellationToken cancellationToken) =>
        await _folderLevels.GetFolderLevels(request.Mix, request.UserId, cancellationToken);
}
