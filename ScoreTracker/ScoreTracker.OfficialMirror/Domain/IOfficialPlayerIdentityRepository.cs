using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IOfficialPlayerIdentityRepository
{
    Task<string> LinkPlayer(MixEnum mix, string username, Guid userId, DateTimeOffset seenAt,
        CancellationToken ct);

    Task<IReadOnlyList<PlayerDimension>> EnsureGameTagLinks(MixEnum mix,
        IReadOnlyCollection<(string Username, Guid UserId)> pairs, DateTimeOffset seenAt, CancellationToken ct);

    Task RelinkUser(Guid fromUserId, Guid toUserId, CancellationToken ct);

    Task<IReadOnlyList<RenameProposal>> WriteFindings(MixEnum mix,
        IReadOnlyCollection<RenameProposal> findings, CancellationToken ct);

    Task<IReadOnlyList<RenameProposal>> GetFindings(MixEnum mix, bool unresolvedOnly, CancellationToken ct);
    Task<RenameProposal?> GetProposal(int id, CancellationToken ct);
    Task SetProposalStatus(int id, string status, CancellationToken ct);

    Task<MergeOutcome> MergePlayers(int oldPlayerId, int newPlayerId, CancellationToken ct);
}
