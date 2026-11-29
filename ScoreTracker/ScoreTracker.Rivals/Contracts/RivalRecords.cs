using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Rivals.Contracts;

[ExcludeFromCodeCoverage]
public sealed record RivalOfMeRecord(
    Guid EdgeId,
    Guid UserId,
    string PlayerName,
    Uri Avatar,
    bool IsPublic,
    bool SharesCommunity,
    bool IsMutual,
    DateTimeOffset AddedAt);

[ExcludeFromCodeCoverage]
public sealed record BlockedPlayerRecord(Guid UserId, string PlayerName, Uri Avatar, DateTimeOffset BlockedAt);

[ExcludeFromCodeCoverage]
public sealed record RivalInvitePreviewRecord(Guid UserId, string PlayerName, Uri Avatar, bool AlreadyRival);

[ExcludeFromCodeCoverage]
public sealed record RivalCandidateRecord(Guid UserId, string PlayerName, Uri Avatar, bool IsPublic,
    bool SharesCommunity, bool AlreadyRival);

[ExcludeFromCodeCoverage]
public sealed record RivalChartScores(
    DateTimeOffset? OfficialAsOf,
    IReadOnlyDictionary<Guid, IReadOnlyList<RivalChartScore>> ByChart)
{
    public static readonly RivalChartScores Empty =
        new(null, new Dictionary<Guid, IReadOnlyList<RivalChartScore>>());
}

[ExcludeFromCodeCoverage]
public sealed record RivalChartScore(
    Guid EdgeId,
    Guid? UserId,
    string? Tag,
    string DisplayName,
    Uri? Avatar,
    int Score,
    PhoenixPlate? Plate,
    bool IsBroken,
    RivalScoreSource Source,
    XXLetterGrade? LegacyGrade = null);

public enum RivalScoreSource
{
    Site,

    Official
}

[ExcludeFromCodeCoverage]
public sealed record RivalHeadToHeadRecord(
    HeadToHeadSubject Subject,
    int YouAhead,
    int TheyAhead,
    int Shared,
    IReadOnlyList<RivalHeadToHeadRow> Rows,
    int OnlyYou = 0,
    int OnlyThem = 0);

[ExcludeFromCodeCoverage]
public sealed record RivalHeadToHeadRow(
    Guid ChartId,
    int? YourScore,
    int? TheirScore,
    RivalScoreSource TheirSource,
    PhoenixPlate? YourPlate = null,
    bool YourIsBroken = false,
    PhoenixPlate? TheirPlate = null,
    bool TheirIsBroken = false,
    XXLetterGrade? YourLegacyGrade = null,
    XXLetterGrade? TheirLegacyGrade = null);
