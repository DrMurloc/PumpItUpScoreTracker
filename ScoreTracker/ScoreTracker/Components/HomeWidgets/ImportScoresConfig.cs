using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.HomeWidgets;

public sealed record ImportScoresConfig
{
    public MixEnum? Mix { get; set; }

    public bool AllMixes { get; set; }

    public bool SkipGameTag { get; set; } = true;

    public bool? RecordBrokenAsBest { get; set; }
}
