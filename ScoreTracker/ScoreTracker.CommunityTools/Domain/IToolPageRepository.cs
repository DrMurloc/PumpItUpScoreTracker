using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.CommunityTools.Domain;

internal interface IToolPageRepository
{
    Task<ToolPageFacts?> GetFacts(Guid toolId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolNameRecord>> GetNamesOwnedBy(Guid ownerUserId,
        CancellationToken cancellationToken = default);
}

[ExcludeFromCodeCoverage]
internal sealed record ToolPageFacts(bool IsMakerBanned, string? OutboundHeaderName, bool HasOutboundHeaderValue,
    bool HasVerificationSecret, int Clicks);
