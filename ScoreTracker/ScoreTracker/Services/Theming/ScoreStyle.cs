using System.Globalization;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services.Theming;

public readonly record struct ScoreStyle(string Style, string GlowClass, string GlowStyle)
{
    public static ScoreStyle Plain { get; } = new(string.Empty, string.Empty, string.Empty);

    public static ScoreStyle For(PeerStanding? standing, GradeProgress? progress, ScoreColorSettings settings)
    {
        var measured = standing is { HasCohort: true };
        var percentile = measured ? standing!.Percentile!.Value : 0;
        var isPerfectGame = progress is { IsPerfectGame: true };
        var token = settings.System switch
        {
            ScoreColorSystem.JudgementSpectrum => measured
                ? ThemeScales.CssVar(ThemeScales.BandFor(percentile))
                : string.Empty,
            ScoreColorSystem.Classic => measured ? ClassicToken(percentile) : string.Empty,
            ScoreColorSystem.GradeMetals => measured ? GradeMetalToken(percentile) : string.Empty,
            ScoreColorSystem.Podium => measured ? PodiumToken(standing!.Place) : string.Empty,
            ScoreColorSystem.SingleHue => measured ? HueToken(percentile) : string.Empty,
            ScoreColorSystem.ResultScreen => measured ? ResultScreenToken(percentile) : string.Empty,
            ScoreColorSystem.ThreeSteps => measured ? ThreeStepToken(percentile) : string.Empty,
            ScoreColorSystem.ActualGrade => progress is { } actual
                ? ThemeScales.GradeColor(actual.Grade)
                : string.Empty,
            _ => string.Empty
        };

        var closeness = settings.IsGradeRule && progress is { } reached
            ? GradeCloseness(settings.Glow, settings.GlowThreshold, reached)
            : null;
        var lit = settings.Glow switch
        {
            GlowRule.PerfectGames => isPerfectGame,
            GlowRule.TopPlaces => isPerfectGame || (measured && standing!.Place <= settings.GlowThreshold),
            GlowRule.TopPercent => isPerfectGame ||
                                   (measured && percentile >= 1 - settings.GlowThreshold / 100.0),
            GlowRule.UnderPointsToNextGrade or GlowRule.LastPercentOfGrade => closeness != null,
            _ => false
        };

        var color = token.Length == 0 ? string.Empty : $"color:{token};";
        if (!lit) return new ScoreStyle(color, string.Empty, string.Empty);
        return closeness is { } near && settings.Strength == GlowStrength.BrighterTheCloser
            ? new ScoreStyle(color, ThemeScales.ScoreGlowCloserClass, CloserGlow(near))
            : new ScoreStyle(color, ThemeScales.ScoreGlowClass, string.Empty);
    }

    private static double? GradeCloseness(GlowRule glow, int threshold, GradeProgress progress)
    {
        if (glow == GlowRule.UnderPointsToNextGrade)
            return progress.PointsToNext < threshold ? 1 - progress.PointsToNext / (double)threshold : null;

        var opensAt = progress.GradeWidth * (100L - threshold);
        var reached = progress.PointsIntoGrade * 100L;
        return reached >= opensAt ? (reached - opensAt) / (double)(progress.GradeWidth * (long)threshold) : null;
    }

    private static string CloserGlow(double closeness)
    {
        var strength = .15 + .85 * Math.Clamp(closeness, 0, 1);
        return string.Create(CultureInfo.InvariantCulture,
            $"text-shadow:0 0 {1.5 + 3.5 * strength:0.0}px color-mix(in srgb, currentColor {35 + 65 * strength:0}%, transparent),0 0 {3 + 15 * strength:0.0}px color-mix(in srgb, currentColor {10 + 75 * strength:0}%, transparent);");
    }

    private static string ClassicToken(double percentile) => percentile switch
    {
        < .10 => "var(--classic-1)",
        < .25 => "var(--classic-2)",
        < .50 => "var(--classic-3)",
        < .75 => "var(--classic-4)",
        < .90 => "var(--classic-5)",
        < .99 => "var(--classic-6)",
        _ => "var(--classic-7)"
    };

    private static string GradeMetalToken(double percentile) => percentile switch
    {
        < .25 => "var(--grade-sub-a)",
        < .50 => "var(--plate-fg)",
        < .75 => "var(--plate-mg)",
        < .90 => "var(--plate-eg)",
        < .99 => "var(--plate-ug)",
        _ => "var(--plate-pg)"
    };

    private static string PodiumToken(int place) => place switch
    {
        1 => "var(--plate-sg)",
        2 => "var(--plate-mg)",
        3 => "var(--plate-fg)",
        _ => string.Empty
    };

    private static string HueToken(double percentile) => percentile switch
    {
        < .25 => "var(--hue-1)",
        < .50 => "var(--hue-2)",
        < .75 => "var(--hue-3)",
        < .90 => "var(--hue-4)",
        < .99 => "var(--hue-5)",
        _ => "var(--hue-6)"
    };

    private static string ResultScreenToken(double percentile) => percentile switch
    {
        < .25 => ThemeScales.JudgmentColor(Judgment.Miss),
        < .50 => ThemeScales.JudgmentColor(Judgment.Bad),
        < .75 => ThemeScales.JudgmentColor(Judgment.Good),
        < .90 => ThemeScales.JudgmentColor(Judgment.Great),
        _ => ThemeScales.JudgmentColor(Judgment.Perfect)
    };

    private static string ThreeStepToken(double percentile) => percentile switch
    {
        < .50 => string.Empty,
        < .90 => "var(--rarity-gold)",
        _ => "var(--rarity-sapphire)"
    };
}
