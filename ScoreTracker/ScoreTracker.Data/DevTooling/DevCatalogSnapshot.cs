using System.Diagnostics.CodeAnalysis;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Data.DevTooling;

internal interface IDevCatalogWriter
{
    Task ReplaceCatalog(DevCatalogSnapshot snapshot, CancellationToken cancellationToken = default);

    Task ReplaceUserScores(Guid localUserId, IReadOnlyList<DevScoreRow> scores,
        CancellationToken cancellationToken = default);
}

[ExcludeFromCodeCoverage]
internal sealed record DevCatalogSnapshot(
    IReadOnlyList<DevSongRow> Songs,
    IReadOnlyList<DevChartRow> Charts,
    IReadOnlyList<DevTierListRow> TierListEntries,
    IReadOnlyList<DevScoringLevelRow> ScoringLevels,
    IReadOnlyList<DevMixVersionRow>? MixVersions = null);

[ExcludeFromCodeCoverage]
internal sealed record DevMixVersionRow(MixEnum Mix, string Name, DateOnly? ReleaseDate, int SortOrder);

[ExcludeFromCodeCoverage]
internal sealed record DevSongRow(string Name, string Type, string Artist, int DurationSeconds,
    string ImageUrl, decimal? MinBpm, decimal? MaxBpm);

[ExcludeFromCodeCoverage]
internal sealed record DevChartRow(Guid ChartId, MixEnum Mix, MixEnum OriginalMix, string SongName,
    string Type, int Level, int? NoteCount, int PlayerCount, string? StepArtist, string? LegacySlot,
    string? Version = null, string? Channel = null, bool IsGhost = false);

[ExcludeFromCodeCoverage]
internal sealed record DevTierListRow(string ListName, MixEnum Mix, Guid ChartId, string Category, int Order);

[ExcludeFromCodeCoverage]
internal sealed record DevScoringLevelRow(MixEnum Mix, Guid ChartId, double ScoringLevel);

[ExcludeFromCodeCoverage]
internal sealed record DevScoreRow(Guid ChartId, MixEnum Mix, DateTimeOffset RecordedAt, int? Score,
    string? LetterGrade, string? Plate, bool IsBroken, string? Source,
    int? Perfects, int? Greats, int? Goods, int? Bads, int? Misses, int? MaxCombo = null);
