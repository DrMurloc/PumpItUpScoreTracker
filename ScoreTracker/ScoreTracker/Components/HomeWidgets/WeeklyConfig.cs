using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public enum WeeklyBoardMode
{
    MatchMyRange,

    Custom,

    All
}

public sealed record WeeklyConfig
{
    public MixEnum? Mix { get; set; }

    public WeeklyBoardMode Mode { get; set; } = WeeklyBoardMode.MatchMyRange;

    public bool IncludeSingles { get; set; } = true;

    public bool IncludeDoubles { get; set; } = true;

    public bool IncludeCoOp { get; set; } = true;

    public int? MinLevel { get; set; }

    public int? MaxLevel { get; set; }
}
