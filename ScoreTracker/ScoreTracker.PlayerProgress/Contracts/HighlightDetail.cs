namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HighlightDetail(
    int? PumbilityRank = null,
    int? FolderDebutOrdinal = null,
    int? PeerCount = null,
    int? PeerBetterCount = null,
    int? PeerPgCount = null,
    string? SkillTitleName = null,
    int? SkillTitleScore = null,
    int? SkillTitleThreshold = null,
    double? PeerPercentile = null,
    int? AttemptsBeforeClear = null,
    int? OfficialPlace = null,
    int? OfficialBoardDepth = null,
    DateTimeOffset? OfficialAsOf = null,
    double? CompetitiveBaseline = null,
    double? PumbilityGain = null,
    double? HardmodeGain = null,
    int? HardmodeRank = null);
