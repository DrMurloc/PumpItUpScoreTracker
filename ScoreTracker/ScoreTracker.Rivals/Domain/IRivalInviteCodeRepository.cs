namespace ScoreTracker.Rivals.Domain;

internal interface IRivalInviteCodeRepository
{
    Task<string?> GetCodeFor(Guid userId, CancellationToken cancellationToken);

    Task<Guid?> GetUserForCode(string code, CancellationToken cancellationToken);

    Task<bool> TrySetCode(Guid userId, string code, DateTimeOffset at, CancellationToken cancellationToken);
}
