using System.Globalization;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services.Theming;

public readonly record struct ScoreStyle(string Style, string GlowClass, string GlowStyle)
{
    public static ScoreStyle Plain { get; } = new(string.Empty, string.Empty, string.Empty);

    public static ScoreStyle For(PeerStanding? standing, GradeProgress? progress, ScoreColorSettings settings)
    {
        var ink = settings.Colors.InkOf(standing is { HasCohort: true } measured ? measured.Place : null, standing?.Cohort ?? 0, progress);
        var color = ink.Color == null ? string.Empty : $"color:{ink.Color};";
        if (!ink.IsLit) return new ScoreStyle(color, string.Empty, string.Empty);
        return ink.Closeness is { } near
            ? new ScoreStyle(color, ThemeScales.ScoreGlowCloserClass, CloserGlow(near))
            : new ScoreStyle(color, ThemeScales.ScoreGlowClass, string.Empty);
    }

    private static string CloserGlow(double closeness)
    {
        var strength = .15 + .85 * Math.Clamp(closeness, 0, 1);
        return string.Create(CultureInfo.InvariantCulture,
            $"text-shadow:0 0 {1.5 + 3.5 * strength:0.0}px color-mix(in srgb, currentColor {35 + 65 * strength:0}%, transparent),0 0 {3 + 15 * strength:0.0}px color-mix(in srgb, currentColor {10 + 75 * strength:0}%, transparent);");
    }
}
