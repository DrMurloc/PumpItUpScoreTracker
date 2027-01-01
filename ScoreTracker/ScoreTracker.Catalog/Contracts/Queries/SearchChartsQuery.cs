using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record SearchChartsQuery : IQuery<ChartSearchResultPage>
{
    public MixEnum Mix { get; init; } = MixEnum.Phoenix;

    public Guid? UserId { get; init; }

    public string? SongNameContains { get; init; }
    public int? LevelMin { get; init; }
    public int? LevelMax { get; init; }
    public IReadOnlyList<ChartType>? Types { get; init; }
    public IReadOnlyList<int>? CoOpPlayerCounts { get; init; }
    public IReadOnlyList<SongType>? SongTypes { get; init; }
    public IReadOnlyList<string>? Artists { get; init; }
    public IReadOnlyList<string>? StepArtists { get; init; }
    public decimal? BpmMin { get; init; }
    public decimal? BpmMax { get; init; }
    public TimeSpan? DurationMin { get; init; }
    public TimeSpan? DurationMax { get; init; }
    public int? NoteCountMin { get; init; }
    public int? NoteCountMax { get; init; }
    public decimal? NpsMin { get; init; }
    public decimal? NpsMax { get; init; }

    public IReadOnlyList<string>? Badges { get; init; }

    public IReadOnlyList<MixEnum>? DebutMixes { get; init; }

    public IReadOnlyList<string>? Versions { get; init; }

    public IReadOnlyList<Channel>? Channels { get; init; }

    public bool DebutsOnly { get; init; }

    public IReadOnlyList<LegacySlot>? LegacySlots { get; init; }

    public IReadOnlyList<TierListCategory>? PassDifficulty { get; init; }
    public IReadOnlyList<TierListCategory>? ScoreDifficulty { get; init; }
    public IReadOnlyList<TierListCategory>? CommunityVote { get; init; }
    public double? ScoringLevelMin { get; init; }
    public double? ScoringLevelMax { get; init; }

    public IReadOnlyList<ChartScoreStateFilter>? ScoreStates { get; init; }
    public PhoenixLetterGrade? PhoenixGradeMin { get; init; }

    public IReadOnlyList<PhoenixPlate>? PhoenixPlates { get; init; }

    public int? PhoenixScoreMin { get; init; }
    public int? PhoenixScoreMax { get; init; }
    public XXLetterGrade? LegacyGradeMin { get; init; }
    public DateTimeOffset? RecordedFrom { get; init; }
    public DateTimeOffset? RecordedTo { get; init; }

    public IReadOnlyList<Guid>? RestrictToChartIds { get; init; }

    public ChartSearchSort Sort { get; init; } = ChartSearchSort.Level;
    public bool SortDescending { get; init; } = true;

    public int? Page { get; init; } = 1;

    public int PageSize { get; init; } = 24;

    public bool IncludeFacetCounts { get; init; }

    public bool IncludeScoreCounts { get; init; }
}
