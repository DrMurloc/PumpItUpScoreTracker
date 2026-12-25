using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components.Theming;

[Says("How somebody’s own scores are colored, as they set it.")]
public sealed record ScoreColors(
    [property: Says("The color set: `JudgementSpectrum`, `Classic`, `GradeMetals`, `Podium`, `SingleHue`, `ResultScreen`, `ThreeSteps`, `ActualGrade` or `None`.")]
    ScoreColorSystem Set,
    [property: Says("The line that lights a score: `PerfectGames`, `TopPlaces`, `TopPercent`, `UnderPointsToNextGrade`, `LastPercentOfGrade` or `Off`.")]
    GlowRule Line,
    [property: Says("Where that line is: so many places, percent or points.")]
    int At,
    [property: Says("`BrighterTheCloser` grows toward the next grade, on the two lines about grades.")]
    GlowStrength Strength = GlowStrength.One)
{
    public static readonly ScoreColors Usual = new(ScoreColorSystem.JudgementSpectrum, GlowRule.TopPercent, 10);

    private static readonly double[] RarityFloors = Enum.GetValues<RarityBand>().Where(band => band != RarityBand.Common).Select(ThemeScales.FloorOf).ToArray();

    private static readonly IReadOnlyDictionary<ScoreColorSystem, (double[] Floors, string?[] Colors)> ByShareBehind = new Dictionary<ScoreColorSystem, (double[] Floors, string?[] Colors)>
    {
        [ScoreColorSystem.JudgementSpectrum] = (RarityFloors, Enum.GetValues<RarityBand>().Select(ThemeScales.CssVar).ToArray()),
        [ScoreColorSystem.Classic] = ([.10, .25, .50, .75, .90, .99], Ramp("classic", 7)),
        [ScoreColorSystem.GradeMetals] = (RarityFloors, ["var(--grade-sub-a)", "var(--plate-fg)", "var(--plate-mg)", "var(--plate-eg)", "var(--plate-ug)", "var(--plate-pg)"]),
        [ScoreColorSystem.SingleHue] = (RarityFloors, Ramp("hue", 6)),
        [ScoreColorSystem.ResultScreen] = ([.25, .50, .75, .90], Enum.GetValues<Judgment>().Select(ThemeScales.JudgmentColor).ToArray()),
        [ScoreColorSystem.ThreeSteps] = ([.50, .90], [null, "var(--rarity-gold)", "var(--rarity-sapphire)"])
    };

    private static readonly string[] Podium = ["var(--plate-sg)", "var(--plate-mg)", "var(--plate-fg)"];

    internal IReadOnlyList<string> Steps => Set == ScoreColorSystem.Podium ? Podium.Reverse().ToArray() : ByShareBehind.TryGetValue(Set, out var steps) ? steps.Colors.Select(color => color ?? "var(--mix-ink)").ToArray() : [];

    public ScoreInk InkOf(int? place, int of, GradeProgress? progress)
    {
        var isPerfectGame = progress is { IsPerfectGame: true };
        var closeness = progress is { } reached ? ClosenessTo(reached) : null;
        var isLit = Line switch
        {
            GlowRule.PerfectGames => isPerfectGame,
            GlowRule.TopPlaces => isPerfectGame || place <= At,
            GlowRule.TopPercent => isPerfectGame || (place is { } at && ThemeScales.PlaceFraction(at, of) >= 1 - At / 100.0),
            _ => closeness != null
        };
        return new ScoreInk(ColorOf(place, of, progress?.Grade), isLit, Strength == GlowStrength.BrighterTheCloser ? closeness : null);
    }

    private string? ColorOf(int? place, int of, PhoenixLetterGrade? grade)
    {
        if (Set == ScoreColorSystem.ActualGrade) return grade is { } letter ? ThemeScales.GradeColor(letter) : null;
        if (place is not { } at) return null;
        if (Set == ScoreColorSystem.Podium) return at <= Podium.Length ? Podium[at - 1] : null;
        return ByShareBehind.TryGetValue(Set, out var steps) ? steps.Colors[steps.Floors.Count(floor => ThemeScales.PlaceFraction(at, of) >= floor)] : null;
    }

    private double? ClosenessTo(GradeProgress progress)
    {
        if (Line == GlowRule.UnderPointsToNextGrade) return progress.PointsToNext < At ? 1 - progress.PointsToNext / (double)At : null;
        if (Line != GlowRule.LastPercentOfGrade) return null;
        var opensAt = progress.GradeWidth * (100L - At);
        var reached = progress.PointsIntoGrade * 100L;
        return reached >= opensAt ? (reached - opensAt) / (double)(progress.GradeWidth * (long)At) : null;
    }

    private static string[] Ramp(string token, int steps) => Enumerable.Range(1, steps).Select(step => $"var(--{token}-{step})").ToArray();
}
