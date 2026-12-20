namespace ScoreTracker.Rivals.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RivalSubject(
    Guid EdgeId,
    Guid? UserId,
    string? Tag,
    string DisplayName,
    Uri? Avatar,
    bool IsOnCurrentBoards,
    RivalCapabilities Capabilities,
    DateTimeOffset AddedAt)
{
    public bool IsGhost => UserId == null;

    public bool Can(RivalCapabilities capability) => Capabilities.HasFlag(capability);
}

[ExcludeFromCodeCoverage]
public sealed record HeadToHeadSubject(Guid UserId, string DisplayName, Uri? Avatar);

[Flags]
public enum RivalCapabilities
{
    None = 0,

    LiveScores = 1,

    FolderCompare = 2,

    Progression = 4,

    OfficialStandings = 8
}
