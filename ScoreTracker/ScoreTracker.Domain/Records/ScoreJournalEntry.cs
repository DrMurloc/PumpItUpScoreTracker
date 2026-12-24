using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record ScoreJournalEntry(
    DateTimeOffset OccurredAt,
    string Source,
    Guid UserId,
    Guid ChartId,
    PhoenixScore? Score,
    PhoenixPlate? Plate,
    bool IsBroken,
    MixEnum Mix = MixEnum.Phoenix,
    Guid? SessionId = null,
    JudgementCounts? Judgements = null,
    bool IsBest = true,
    XXScore? LegacyScore = null,
    XXLetterGrade? LegacyGrade = null,
    bool IsStageBroken = false,
    StageBreakCause Cause = default)
{
    public const string ManualSource = "manual";
    public const string OfficialImportSource = "officialImport";
    public const string CsvSource = "csv";

    public const string PlaysApiSourcePrefix = "api:";

    public const string SongListSource = PlaysApiSourcePrefix + "watcher-songlist";

    public const string BackfillSource = "backfill";

    private static readonly TimeSpan OfficialSiteOffset = TimeSpan.FromHours(9);

    public bool HasADate => Source.StartsWith(PlaysApiSourcePrefix, StringComparison.Ordinal)
        ? Source != SongListSource
        : Source == OfficialImportSource && IsOnTheOfficialSitesClock(OccurredAt);

    public static bool IsOnTheOfficialSitesClock(DateTimeOffset moment)
    {
        return moment.Offset == OfficialSiteOffset;
    }
}
