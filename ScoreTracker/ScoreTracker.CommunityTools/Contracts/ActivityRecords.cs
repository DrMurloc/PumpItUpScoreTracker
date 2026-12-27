namespace ScoreTracker.CommunityTools.Contracts;

public enum ToolActivityKind
{
    DeliverySucceeded,
    DeliveryTimedOut,
    DeliveryRejected,
    DeliveryUnreachable,

    RateLimited,

    KeyUsed,

    KeyExpired,
    PlayerConnected,
    PlayerDisconnected,

    DirectoryClicked
}

[ExcludeFromCodeCoverage]
public sealed record ToolActivityRecord(
    Guid Id,
    ToolActivityKind Kind,
    DateTimeOffset OccurredAt,
    DateTimeOffset? WindowStart,
    int Count,
    string? Detail,
    int? RemoteStatusCode,
    string? DeliveryId,
    Guid? DeliveryRowId,
    bool CanReplay)
{
    public bool IsWaiting { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record ToolActivitySummary(
    int Deliveries,
    int Failures,
    int RateLimited,
    int ConnectedPlayers,
    int Calls,
    int Clicks);
