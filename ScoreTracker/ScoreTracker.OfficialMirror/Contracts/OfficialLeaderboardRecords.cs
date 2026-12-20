using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Contracts;

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerRecord(int PlayerId, string Username, Uri? AvatarUrl, Guid? UserId,
    bool IsSupplemented = false);

[ExcludeFromCodeCoverage]
public sealed record WeeklyHighlightsRecord(
    DateTimeOffset SnapshotAt,
    DateTimeOffset? PreviousSnapshotAt,
    IReadOnlyList<OfficialMoverRecord> Movers,
    IReadOnlyList<OfficialBoardsClimbedRecord> BoardsClimbed,
    IReadOnlyList<OfficialGradeFirstRecord> WorldFirsts,
    IReadOnlyList<OfficialNewNumberOneRecord> NewNumberOnes,
    WeeklyPulseRecord? Pulse = null,
    IReadOnlyList<OfficialGainerRecord>? Gainers = null,
    IReadOnlyList<OfficialDebutRecord>? Debuts = null,
    IReadOnlyList<OfficialFloorMarkRecord>? Floors = null);

[ExcludeFromCodeCoverage]
public sealed record WeeklyPulseRecord(int NewEntries, int UpscoredEntries, int PlayersActive, int DebutCount);

[ExcludeFromCodeCoverage]
public sealed record OfficialGainerRecord(OfficialPlayerRecord Player, decimal PreviousPumbility,
    decimal NewPumbility, int PreviousRank, int NewRank);

[ExcludeFromCodeCoverage]
public sealed record OfficialDebutRecord(OfficialPlayerRecord Player, int BestPlace);

[ExcludeFromCodeCoverage]
public sealed record OfficialFloorMarkRecord(int Rank, decimal Value, decimal? PreviousValue,
    int? LevelForSS, int? PreviousLevelForSS);

[ExcludeFromCodeCoverage]
public sealed record OfficialMoverRecord(OfficialPlayerRecord Player, int PreviousRank, int NewRank,
    decimal Pumbility);

[ExcludeFromCodeCoverage]
public sealed record OfficialBoardsClimbedRecord(OfficialPlayerRecord Player, int BoardsClimbed,
    int NetPlacesGained, int? NewBoards = null);

[ExcludeFromCodeCoverage]
public sealed record OfficialGradeFirstRecord(OfficialPlayerRecord Player, Guid? ChartId, string? ChartType,
    int? Level, string GradeBand, int Score, bool IsFolderFirst);

[ExcludeFromCodeCoverage]
public sealed record OfficialNewNumberOneRecord(OfficialPlayerRecord Player, Guid ChartId, int Score,
    OfficialPlayerRecord? Dethroned);

[ExcludeFromCodeCoverage]
public sealed record OfficialRankingsRecord(DateTimeOffset? SnapshotAt, bool RatingIsOfficial,
    IReadOnlyList<OfficialRankingRecord> Rankings);

[ExcludeFromCodeCoverage]
public sealed record OfficialRankingRecord(int Rank, int? PreviousRank, OfficialPlayerRecord Player,
    decimal Rating, int BoardsInTop, RecapPlayerType? PlayerType);

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerProfileRecord(
    OfficialPlayerRecord Player,
    RecapPlayerType? PlayerType,
    decimal? Pumbility,
    int? PumbilityRank,
    int? PumbilityRankDelta,
    int BoardsInTop,
    int NumberOnes,
    int BestPlace,
    int TopTens,
    IReadOnlyList<OfficialPlayerHistoryPoint> History,
    IReadOnlyList<OfficialPlayerChartRecord> Placements,
    bool PumbilityIsSupplemented = false,
    IReadOnlyList<OfficialPlayerPoolRecord>? Pools = null);

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerPoolRecord(string Type, decimal? Published, bool IsComplete);

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerHistoryPoint(DateTimeOffset At, decimal? Pumbility, int? PumbilityRank,
    int BoardsInTop);

[ExcludeFromCodeCoverage]
public sealed record OfficialPlayerChartRecord(Guid ChartId, int? Place, int? PlaceDelta, int Score,
    double ComputedRating, bool IsSupplemented = false);

[ExcludeFromCodeCoverage]
public sealed record SupplementedSummaryRecord(int Players, int Rows, DateTimeOffset? AsOf);

[ExcludeFromCodeCoverage]
public sealed record OfficialPopularityRecord(Guid ChartId, int Place, int? PreviousPlace,
    IReadOnlyList<int> RecentPlaces);

[ExcludeFromCodeCoverage]
public sealed record ImportRunRecord(int SnapshotId, DateTimeOffset StartedAt, DateTimeOffset? CompletedAt,
    bool IsBaseline, string Stage, int BoardsExpected, int BoardsWritten, int BoardsSkipped, string? Error,
    bool CanFinish);
