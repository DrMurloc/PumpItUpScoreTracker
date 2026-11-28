using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts;

public enum MoMEntryOutcome
{
    Added,

    Replaced,

    Kept,

    Rejected,

    Ineligible
}

[ExcludeFromCodeCoverage]
public sealed record MoMEntryResult(MoMEntryOutcome Outcome, PhoenixScore? PreviousScore);

[ExcludeFromCodeCoverage]
public sealed record MoMDraftView(
    Guid SessionId,
    Guid BoardId,
    Guid SeasonId,
    string SeasonName,
    MixEnum Mix,
    ChartType ChartType,
    bool IsPublished,
    TimeSpan Window,
    TimeSpan SongTime,
    TimeSpan SongTimeBeforeLast,
    int TotalScore,
    Uri? VideoUrl,
    IReadOnlyList<MoMSessionChart> Charts)
{
    public bool WindowFull => SongTime >= Window;
}
