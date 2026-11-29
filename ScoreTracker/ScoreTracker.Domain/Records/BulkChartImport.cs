using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record BulkChartsParseResult(
    IReadOnlyList<BulkSongParseResult> Songs,
    IReadOnlyList<string> GlobalErrors);

[ExcludeFromCodeCoverage]
public sealed record BulkSongParseResult(
    int Index,
    string DisplayName,
    BulkSongSpec? Song,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string>? Warnings = null);

[ExcludeFromCodeCoverage]
public sealed record BulkSongSpec(
    Name Name,
    Name KoreanName,
    Name Artist,
    SongType Type,
    Bpm Bpm,
    TimeSpan Duration,
    Uri ImageUrl,
    IReadOnlyList<BulkChartSpec> Charts,
    Channel? Channel = null);

[ExcludeFromCodeCoverage]
public sealed record BulkChartSpec(
    ChartType Type,
    DifficultyLevel Level,
    Name StepArtist,
    Name ChannelName,
    Uri VideoUrl);
