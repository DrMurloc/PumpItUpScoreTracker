using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartSearchResultPage(IReadOnlyList<ChartSearchResult> Results, int TotalCount,
    ChartSearchFacetCounts? FacetCounts = null);

[ExcludeFromCodeCoverage]
public sealed record ChartSearchFacetCounts(
    IReadOnlyDictionary<ChartType, int> Types,
    IReadOnlyDictionary<SongType, int> SongTypes,
    IReadOnlyDictionary<string, int> Badges,
    IReadOnlyDictionary<TierListCategory, int> PassDifficulty,
    IReadOnlyDictionary<TierListCategory, int> ScoreDifficulty,
    IReadOnlyDictionary<TierListCategory, int> CommunityVote,
    IReadOnlyDictionary<LegacySlot, int> LegacySlots,
    IReadOnlyDictionary<MixEnum, int> DebutMixes,
    IReadOnlyDictionary<ChartScoreStateFilter, int> ScoreStates,
    IReadOnlyDictionary<int, int> CoOpPlayerCounts,
    IReadOnlyDictionary<string, int>? Versions = null,
    IReadOnlyDictionary<Channel, int>? Channels = null);

[ExcludeFromCodeCoverage]
public sealed record ChartSearchRanges(
    int? BpmMin, int? BpmMax,
    decimal? NpsMin, decimal? NpsMax,
    int? NoteCountMin, int? NoteCountMax,
    int? DurationSecondsMin, int? DurationSecondsMax,
    double? ScoringLevelMin, double? ScoringLevelMax);

public enum ChartSearchSort
{
    Level,
    ScoringLevel,
    Popularity,
    PassDifficulty,
    DebutEra,
    Name,
    Bpm,
    Nps,
    Duration,
    MyGrade,
    MyRecent,
    YoursFirst,
    MixesItStoodOn,
    LevelChanges
}

public enum ChartScoreStateFilter
{
    Unplayed,
    Played,
    Passed,
    Failed
}

[ExcludeFromCodeCoverage]
public sealed record ChartSearchResult(
    Chart Chart,
    MixEnum DebutMix,
    IReadOnlyList<ChartBadge> Badges,
    decimal? Nps,
    TierListCategory? PassDifficulty,
    TierListCategory? ScoreDifficulty,
    TierListCategory? CommunityVote,
    double? ScoringLevel,
    double? CommunityVoteRating,
    int ScoreCount,
    int PgCount,
    ChartSearchMyState? My)
{
    public IReadOnlyList<ChartOnAMix> Life { get; init; } = [];

    public int LevelChanges { get; init; }

    public ChartOnAMix? Elsewhere =>
        My != null ? null : Life.Where(on => on.My != null && on.Mix != Chart.Mix).MaxBy(on => on.Mix.DisplayOrder());
}

[ExcludeFromCodeCoverage]
public sealed record ChartOnAMix(MixEnum Mix, int Level, LegacySlot? Slot, ChartSearchMyState? My);

[ExcludeFromCodeCoverage]
public sealed record ChartBadge(string Key, string DisplayName, BadgeCategory? Category);

[ExcludeFromCodeCoverage]
public sealed record ChartSearchMyState(
    int? PhoenixScore,
    PhoenixLetterGrade? PhoenixGrade,
    PhoenixPlate? PhoenixPlate,
    XXLetterGrade? LegacyGrade,
    int? LegacyScore,
    bool IsBroken,
    bool Passed,
    DateTimeOffset? RecordedOn,
    JudgementCounts? Judgements = null);
