using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MoMImportPlay(
    int Index,
    Chart Chart,
    DateTimeOffset PlayedAt,
    PhoenixScore? Score,
    PhoenixPlate? Plate,
    bool IsBroken,
    bool IsStageBroken,
    bool WrongType);

[ExcludeFromCodeCoverage]
public sealed record MoMImportBlock(
    int StartIndex,
    int EndIndex,
    DateTimeOffset From,
    DateTimeOffset To,
    int Plays,
    TimeSpan SongTime,
    TimeSpan RestTime,
    bool MixedTypes,
    TimeSpan? GapBefore);

[ExcludeFromCodeCoverage]
public sealed record MoMImportChecks(
    int Charts,
    int Points,
    TimeSpan SongTime,
    bool OverWindowBeforeLast,
    TimeSpan Span,
    bool SpanOverWindow,
    TimeSpan? LongestBreak,
    Name? LongestBreakBefore,
    DateTimeOffset? LongestBreakAt,
    IReadOnlyList<Name> StageBreaksSkipped,
    int WrongTypeSkipped,
    int RepeatPlays);

[ExcludeFromCodeCoverage]
public sealed record MoMImportCandidates(
    ChartType ChartType,
    TimeSpan Window,
    IReadOnlyList<MoMImportPlay> Plays,
    IReadOnlyList<MoMImportBlock> Blocks,
    int SelectedStart,
    int SelectedEnd,
    MoMImportChecks Checks);

[ExcludeFromCodeCoverage]
public sealed record MoMReplacedPlay(Guid ChartId, PhoenixScore PreviousScore);

[ExcludeFromCodeCoverage]
public sealed record MoMImportResult(
    int Added,
    int Replaced,
    int Kept,
    int Skipped,
    IReadOnlyList<MoMReplacedPlay> Replacements);
