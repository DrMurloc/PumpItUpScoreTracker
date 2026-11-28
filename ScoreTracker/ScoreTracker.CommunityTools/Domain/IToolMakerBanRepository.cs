namespace ScoreTracker.CommunityTools.Domain;

internal interface IToolMakerBanRepository
{
    Task<ToolMakerBan?> GetBan(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ToolMakerBan>> GetBans(CancellationToken cancellationToken = default);

    Task Ban(ToolMakerBan ban, CancellationToken cancellationToken = default);

    Task Lift(Guid userId, CancellationToken cancellationToken = default);

    Task SetNotes(Guid userId, string? notes, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> BannedAmong(IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);
}

[ExcludeFromCodeCoverage]
internal sealed record ToolMakerBan(Guid UserId, DateTimeOffset BannedAt, Guid BannedByUserId,
    string? Notes);
