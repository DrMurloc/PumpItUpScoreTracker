using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.ChartIntelligence.Contracts;

[ExcludeFromCodeCoverage]
public abstract record ChartVerdictFacet;

public sealed record PassVsScoreVerdict(TierListCategory PassTier, TierListCategory ScoreTier)
    : ChartVerdictFacet
{
    public static PassVsScoreVerdict? Of(TierListCategory? pass, TierListCategory? score)
    {
        if (pass is null or TierListCategory.Unrecorded || score is null or TierListCategory.Unrecorded) return null;
        return pass == TierListCategory.Medium && score == TierListCategory.Medium
            ? null
            : new PassVsScoreVerdict(pass.Value, score.Value);
    }
}

[ExcludeFromCodeCoverage]
public sealed record PassBandVerdict(int LowerLevel, int UpperLevel) : ChartVerdictFacet;

[ExcludeFromCodeCoverage]
public sealed record YieldKneeVerdict(int KneeLevel) : ChartVerdictFacet;

[ExcludeFromCodeCoverage]
public sealed record LetterWallVerdict(ParagonLevel WallGrade, double PercentileJump) : ChartVerdictFacet;

[ExcludeFromCodeCoverage]
public sealed record PlateResidualVerdict(int StepsVsExpected) : ChartVerdictFacet;

[ExcludeFromCodeCoverage]
public sealed record StyleFingerprintVerdict(
    IReadOnlyList<BadgeCoverageRecord> TopBadges,
    bool IsSustained) : ChartVerdictFacet;

[ExcludeFromCodeCoverage]
public sealed record BadgeCoverageRecord(string Badge, string DisplayName, double Coverage);

[ExcludeFromCodeCoverage]
public sealed record CruxVerdict(
    IReadOnlyList<BadgeCoverageRecord> Badges,
    double Peakiness,
    double Position,
    double DurationSeconds) : ChartVerdictFacet
{
    public CruxPlacement Placement => Position >= 0.66 ? CruxPlacement.Closing
        : Position >= 0.33 ? CruxPlacement.Middle
        : CruxPlacement.Opening;
}

public enum CruxPlacement
{
    Opening,
    Middle,
    Closing
}

[ExcludeFromCodeCoverage]
public sealed record HistoryVerdict(MixEnum DebutMix, IReadOnlyList<MixLevelRecord> Levels,
    IReadOnlyList<ChartHistoryEvent> Events) : ChartVerdictFacet
{
    public HistoryVerdict(MixEnum debutMix, IReadOnlyList<MixLevelRecord> levels)
        : this(debutMix, levels, Array.Empty<ChartHistoryEvent>())
    {
    }
}

[ExcludeFromCodeCoverage]
public sealed record ChartHistoryEvent(MixEnum Mix, ChartHistoryEventKind Kind, VersionStamp? Stamp, int? Level,
    int Delta);

public enum ChartHistoryEventKind
{
    Debuted,
    Rerated,
    Removed,
    Revived
}

[ExcludeFromCodeCoverage]
public sealed record MixLevelRecord(MixEnum Mix, int Level, VersionStamp? AddedIn = null);

[ExcludeFromCodeCoverage]
public sealed record PopulationVerdict(int ScoresTracked, double PassRate) : ChartVerdictFacet
{
    private static readonly IReadOnlyDictionary<PhoenixLetterGrade, int> NoPasses =
        new Dictionary<PhoenixLetterGrade, int>();

    public IReadOnlyDictionary<PhoenixLetterGrade, int> PassesByGrade { get; init; } = NoPasses;
}
