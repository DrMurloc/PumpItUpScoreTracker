namespace ScoreTracker.Operations.Contracts;

public enum IssueCause
{
    SomebodyLeft,
    OutOfMemory,
    SlowDatabase,
    SilentPiuGame,
    BareMixLink,
    LatePress,
    BrokenScript,
    NobodySignedIn,
    DiscordReconnect,
    DiscordRefusal,
    RefusedCall,
    OldFile,
    MissingSteps,
    WrongDoor,
    CrashedWork
}

public enum IssueState
{
    New,
    MoreThanUsual,
    NowAndThen,
    Everyday,
    Rare
}

public sealed record TransientIssue(string Key, IssueCause? Cause, IssueState State, IReadOnlyList<double> Days, int DaysSeen, DateTimeOffset First, DateTimeOffset Last, double TimesItsUsualDay)
{
    public const string KeyStart = "issue:";

    public string? Call { get; init; }

    public IReadOnlyList<string> AskedBy { get; init; } = [];

    public IssueOrigin? Origin { get; init; }

    public IReadOnlyList<AlikeErrorsRecord> Errors { get; init; } = [];

    public bool HasMoreErrors { get; init; }

    public IReadOnlyList<RunRecord> Crashes { get; init; } = [];

    public bool IsNews => State is IssueState.New or IssueState.MoreThanUsual;
}

[ExcludeFromCodeCoverage]
public sealed record IssueOrigin(string Country, double Share);

[ExcludeFromCodeCoverage]
public sealed record AlikeErrorsRecord(string Kind, string Text, IReadOnlyList<string> Places);

[ExcludeFromCodeCoverage]
public sealed record TransientIssuesRecord(IReadOnlyList<TransientIssue> Shown, IReadOnlyList<TransientIssue> PutAway, IReadOnlyList<string> NoLongerPutAway)
{
    public bool HasMore { get; init; }
}
