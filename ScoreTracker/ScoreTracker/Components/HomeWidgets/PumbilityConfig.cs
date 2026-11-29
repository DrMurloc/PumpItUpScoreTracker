using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public sealed record PumbilityConfig
{
    public MixEnum? Mix { get; set; }

    public ChartType? MatchDimension { get; set; }
}
