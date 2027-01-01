using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal sealed record SnapshotRun(int Id, DateTimeOffset StartedAt, DateTimeOffset? CompletedAt,
    bool IsBaseline, string Stage, int BoardsExpected, int BoardsWritten, int BoardsSkipped, string? Error,
    DateTimeOffset LastProgressAt = default);

internal sealed record BoardDimension(int Id, string LeaderboardType, string Name,
    Guid? ChartId, string? ChartType, int? Level);

internal sealed record PlayerDimension(int Id, string Username, Uri? Avatar, Guid? UserId,
    DateTimeOffset LastSeenAt = default);

internal sealed record PlacementRow(int LeaderboardId, int PlayerId, int Place, decimal Score,
    bool IsSupplemented = false);

internal enum PlacementScope
{
    OfficialOnly,

    IncludingSupplemented
}

internal sealed record ChartBoardScore(int PlayerId, Guid ChartId, string ChartType, int Level, decimal Score);

internal sealed record ChartBoardDepth(int LeaderboardId, Guid ChartId, int Places, decimal Lowest);

internal sealed record BoardRecordRow(int LeaderboardId, int HighScore, int AchievedSnapshotId);

internal sealed record CrossMixRecordHighs(
    IReadOnlyDictionary<Guid, int> ChartBandRanks,
    IReadOnlyDictionary<(string ChartType, int Level), int> FolderBandRanks)
{
    public static readonly CrossMixRecordHighs Empty = new(
        new Dictionary<Guid, int>(), new Dictionary<(string, int), int>());
}

internal sealed record FolderRecordRow(string ChartType, int Level, int HighScore, int AchievedSnapshotId);

internal sealed record HighlightRow(string Kind, int SortOrder, int? PlayerId, int? DethronedPlayerId,
    int? LeaderboardId, Guid? ChartId, string? ChartType, int? Level, string? GradeBand,
    decimal? Score, decimal? PrevValue, decimal? NewValue);

internal enum MergeOutcome
{
    Merged,

    PlayerGone,

    DifferentAccounts
}

internal static class VanishVerdicts
{
    public const string Merge = "Merge";

    public const string Ambiguous = "Ambiguous";

    public const string Suspicious = "Suspicious";

    public const string Propose = "Propose";

    public const string DroppedOff = "DroppedOff";
}

internal sealed record RenameEvidence(int OldPlacements, int BoardsPresent, int ExactNonPgMatches,
    int ExactPerfectGames, int RunnerUpExactMatches, int SuspiciousAbsences, bool AvatarMatched)
{
    public static readonly RenameEvidence None = new(0, 0, 0, 0, 0, 0, false);
}

internal sealed record RenameProposal(int Id, int OldPlayerId, int? NewPlayerId, string OldUsername,
    string? NewUsername, string Verdict, RenameEvidence Evidence, string Status, int CreatedSnapshotId,
    MixEnum? Mix = null);

internal sealed record PlayerChartPlacement(int PlayerId, Guid ChartId, int Place, decimal Score);

internal sealed record PlayerChartScoreRow(int PlayerId, Guid ChartId, int Level, int Score);

internal sealed record BoardChartScoreRow(int PlayerId, Guid ChartId, int Level, int Score,
    ChartType Type);

internal sealed record PlacementDetail(int PlayerId, int LeaderboardId, string LeaderboardType, string BoardName,
    Guid? ChartId, string? ChartType, int? Level, int Place, decimal Score, bool IsSupplemented = false);

internal sealed record PlayerTimelineRow(int SnapshotId, DateTimeOffset CompletedAt, string LeaderboardType,
    string BoardName, Guid? ChartId, int Place, decimal Score, bool IsSupplemented = false);

internal static class LeaderboardTypes
{
    public const string Rating = "Rating";
    public const string Chart = "Chart";
}

internal static class HighlightKinds
{
    public const string PumbilityMover = "PumbilityMover";
    public const string BoardsClimbed = "BoardsClimbed";
    public const string NewNumberOne = "NewNumberOne";
    public const string ChartGradeFirst = "ChartGradeFirst";
    public const string FolderGradeFirst = "FolderGradeFirst";

    public const string WeeklyPulse = "WeeklyPulse";

    public const string PumbilityGainer = "PumbilityGainer";

    public const string Debut = "Debut";

    public const string FloorMark = "FloorMark";
}

internal static class ProposalStatuses
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Dismissed = "Dismissed";

    public const string AutoAccepted = "AutoAccepted";
}

internal sealed record WaitingOnTheBoards(int Renames, int MissingCharts, int ImportsToday, int ImportsFailedOnPiuGame);
