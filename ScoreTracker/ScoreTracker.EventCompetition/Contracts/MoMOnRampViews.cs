using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MoMRecordedNight(Guid SessionId, ChartType ChartType, int Place, int Of, int TotalScore);

[ExcludeFromCodeCoverage]
public sealed record MoMSessionCandidate(
    Guid BoardId,
    ChartType ChartType,
    int Charts,
    TimeSpan SongTime,
    TimeSpan Rest,
    DateTimeOffset From,
    DateTimeOffset To,
    int StageBreaks);

[ExcludeFromCodeCoverage]
public sealed record MoMOnRamp(Guid? RecordBoardId, MoMRecordedNight? Recorded, MoMSessionCandidate? Candidate);
