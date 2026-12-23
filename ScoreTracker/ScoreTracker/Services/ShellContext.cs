using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public sealed class ShellContext
{
    public MixEnum? CurrentMix { get; set; }

    public MixEnum ThemeMix { get; set; } = MixEnum.Phoenix;
}
