namespace ScoreTracker.CommunityTools.Contracts;

public enum ToolKind
{
    Integrated,

    ListingOnly
}

public enum ToolVisibility
{
    Private,

    PendingApproval,

    Public,

    Rejected
}

public enum WebhookMode
{
    None,

    PlayerPing,

    ScorePush,

    PiuGameSession
}

public enum ShareSource
{
    Direct,

    AllTools
}

public enum DeliveryStatus
{
    Pending,
    Succeeded,

    Failed,

    Abandoned
}

public enum WebhookFailureReason
{
    None,
    Timeout,
    DnsFailure,
    TlsFailure,

    ClientError,

    ServerError,

    InvalidResponse,

    RefusedTarget
}
