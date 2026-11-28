namespace ScoreTracker.OfficialMirror.Domain;

internal interface IAccountPurgeRepository
{
    Task UnlinkUser(Guid userId, CancellationToken cancellationToken = default);

    Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default);
}
