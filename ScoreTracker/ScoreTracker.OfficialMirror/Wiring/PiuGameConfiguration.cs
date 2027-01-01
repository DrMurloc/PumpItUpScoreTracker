using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Wiring;

public sealed class PiuGameConfiguration
{
    public string BaseUrl { get; set; } = "https://phoenix.piugame.com";

    public string Phoenix2BaseUrl { get; set; } = "https://piugame.com";

    public string UcsBaseUrl { get; set; } = "https://ucs.piugame.com";

    public string AmPassUrl { get; set; } = "https://am-pass.net";

    public string? ServiceUsername { get; set; }

    public string? ServicePassword { get; set; }

    public int SweepRequestDelayMilliseconds { get; set; } = 250;

    public int RetryBaseDelayMilliseconds { get; set; } = 1000;

    public int LanguageLimitMilliseconds { get; set; } = 15000;

    public string BaseUrlFor(MixEnum mix)
    {
        return MixProfiles.For(mix).OfficialSite switch
        {
            MixEnum.Phoenix => BaseUrl,
            MixEnum.Phoenix2 => Phoenix2BaseUrl,
            _ => throw new ArgumentOutOfRangeException(nameof(mix), mix, "No official site host for mix")
        };
    }
}
