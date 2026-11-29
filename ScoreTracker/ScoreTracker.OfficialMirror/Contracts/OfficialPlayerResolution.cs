namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerResolution(
    string Tag,
    Guid? LinkedUserId,
    Uri? Avatar,
    bool IsOnCurrentBoards);
