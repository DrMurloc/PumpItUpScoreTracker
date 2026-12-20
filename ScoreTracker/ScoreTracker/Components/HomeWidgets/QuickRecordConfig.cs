using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public sealed record QuickRecordConfig
{
    public MixEnum? Mix { get; set; }

    public bool AllMixes { get; set; }

    public bool RememberLastMix { get; set; }
}
