using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Contracts;

namespace ScoreTracker.Web.Services;

public sealed class ShellContext
{
    public MixEnum? CurrentMix { get; set; }

    public MixEnum ThemeMix { get; set; } = IUiSettingsAccessor.DefaultMix;
}
