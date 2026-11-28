using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Components.HomeWidgets;

public sealed record FolderLevelsTarget
{
    public ChartTypeCategory Type { get; set; } = ChartTypeCategory.Single;

    public int Level { get; set; } = 20;
}

public sealed record FolderLevelsConfig
{
    public MixEnum? Mix { get; set; }

    public List<FolderLevelsTarget> Folders { get; set; } = new();
}
