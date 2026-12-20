namespace ScoreTracker.Web.Services.Theming;

public enum ScoreColorSystem
{
    JudgementSpectrum,

    Classic,

    GradeMetals,

    Podium,

    SingleHue,

    ResultScreen,

    ThreeSteps,

    ActualGrade,

    None
}

public enum GlowRule
{
    PerfectGames,
    TopPlaces,
    TopPercent,
    Off,

    UnderPointsToNextGrade,

    LastPercentOfGrade
}

public enum GlowStrength
{
    One,

    BrighterTheCloser
}

public sealed record ScoreColorSettings(
    ScoreColorSystem System,
    GlowRule Glow,
    int GlowThreshold,
    GlowStrength Strength = GlowStrength.One)
{
    public const string SettingKey = "Universal__ScoreColors";

    public const int DefaultPlaces = 1;
    public const int DefaultPercent = 10;
    public const int MaxPeerThreshold = 50;
    public const int DefaultPoints = 1000;
    public const int MaxPoints = 5000;
    public const int DefaultGradePercent = 20;
    public const int MaxGradePercent = 100;

    private const string Version = "v1";

    public static ScoreColorSettings Default { get; } = new(ScoreColorSystem.JudgementSpectrum, GlowRule.TopPercent,
        DefaultPercent);

    public bool UsesStanding => System is not (ScoreColorSystem.ActualGrade or ScoreColorSystem.None);

    public bool IsGradeRule => IsGradeRuleFor(Glow);

    public static bool IsGradeRuleFor(GlowRule glow) =>
        glow is GlowRule.UnderPointsToNextGrade or GlowRule.LastPercentOfGrade;

    public string Serialize() =>
        $"{Version},system={System},glow={Glow},{(IsGradeRule ? "near" : "threshold")}={GlowThreshold},strength={Strength}";

    public static ScoreColorSettings Parse(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return Default;
        var tokens = stored.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!tokens.Contains(Version, StringComparer.OrdinalIgnoreCase)) return Default;

        var system = Default.System;
        var glow = Default.Glow;
        var strength = Default.Strength;
        int? threshold = null;
        int? near = null;
        foreach (var token in tokens)
        {
            var split = token.IndexOf('=');
            if (split <= 0) continue;
            var key = token[..split];
            var value = token[(split + 1)..];
            if (key.Equals("system", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<ScoreColorSystem>(value, true, out var parsedSystem))
                system = parsedSystem;
            else if (key.Equals("glow", StringComparison.OrdinalIgnoreCase) &&
                     Enum.TryParse<GlowRule>(value, true, out var parsedGlow))
                glow = parsedGlow;
            else if (key.Equals("threshold", StringComparison.OrdinalIgnoreCase) &&
                     int.TryParse(value, out var parsedThreshold))
                threshold = parsedThreshold;
            else if (key.Equals("near", StringComparison.OrdinalIgnoreCase) &&
                     int.TryParse(value, out var parsedNear))
                near = parsedNear;
            else if (key.Equals("strength", StringComparison.OrdinalIgnoreCase) &&
                     Enum.TryParse<GlowStrength>(value, true, out var parsedStrength))
                strength = parsedStrength;
        }

        return new ScoreColorSettings(system, glow, Clamp(glow, IsGradeRuleFor(glow) ? near : threshold), strength);
    }

    public static int Clamp(GlowRule glow, int? threshold)
    {
        var (fallback, max) = glow switch
        {
            GlowRule.TopPlaces => (DefaultPlaces, MaxPeerThreshold),
            GlowRule.UnderPointsToNextGrade => (DefaultPoints, MaxPoints),
            GlowRule.LastPercentOfGrade => (DefaultGradePercent, MaxGradePercent),
            _ => (DefaultPercent, MaxPeerThreshold)
        };
        return Math.Clamp(threshold ?? fallback, 1, max);
    }
}
