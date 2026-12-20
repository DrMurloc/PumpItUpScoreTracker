using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public sealed record CompetitiveLevelConfig
{
    public List<MixEnum>? Mixes { get; set; }

    public int RangeMonths { get; set; }

    public bool ShowSingles { get; set; } = true;

    public bool ShowDoubles { get; set; } = true;
}
