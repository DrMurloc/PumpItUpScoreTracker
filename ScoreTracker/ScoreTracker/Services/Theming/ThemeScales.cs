using System.Globalization;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services.Theming;

public enum RarityBand
{
    Common,
    Silver,
    Emerald,
    Gold,
    Sapphire,
    Prism
}

public static class ThemeScales
{
    public static RarityBand BandFor(double percentile) => percentile switch
    {
        < SilverFloor => RarityBand.Common,
        < EmeraldFloor => RarityBand.Silver,
        < GoldFloor => RarityBand.Emerald,
        < SapphireFloor => RarityBand.Gold,
        < PrismFloor => RarityBand.Sapphire,
        _ => RarityBand.Prism
    };

    private const double SilverFloor = .25;
    private const double EmeraldFloor = .50;
    private const double GoldFloor = .75;
    private const double SapphireFloor = .90;
    private const double PrismFloor = .99;

    public static double FloorOf(RarityBand band) => band switch
    {
        RarityBand.Silver => SilverFloor,
        RarityBand.Emerald => EmeraldFloor,
        RarityBand.Gold => GoldFloor,
        RarityBand.Sapphire => SapphireFloor,
        RarityBand.Prism => PrismFloor,
        _ => 0
    };

    public static string CssVar(RarityBand band) => band switch
    {
        RarityBand.Common => "var(--rarity-common)",
        RarityBand.Silver => "var(--rarity-silver)",
        RarityBand.Emerald => "var(--rarity-emerald)",
        RarityBand.Gold => "var(--rarity-gold)",
        RarityBand.Sapphire => "var(--rarity-sapphire)",
        _ => "var(--rarity-prism)"
    };

    public static string RarityStyle(double? percentile) =>
        percentile == null ? string.Empty : $"color:{CssVar(BandFor(percentile.Value))};";

    public static double PlaceFraction(int place, int fieldSize) =>
        fieldSize <= 0 || place <= 0 ? 0 : Math.Clamp((fieldSize - place + 1) / (double)fieldSize, 0, 1);

    public static string PlaceStyle(int place, int fieldSize) => RarityStyle(PlaceFraction(place, fieldSize));

    public static string RarityClass(RarityBand band) => band switch
    {
        RarityBand.Gold => "rarity-glow-1",
        RarityBand.Sapphire => "rarity-glow-2",
        RarityBand.Prism => "rarity-glow-3",
        _ => string.Empty
    };

    public static string DifficultyColor(TierListCategory category) =>
        $"var(--diff-{DifficultySlug(category)})";

    public static string PumbilityColor(TierListCategory category) => category switch
    {
        TierListCategory.Overrated => "var(--rarity-prism)",
        TierListCategory.VeryEasy => "var(--rarity-sapphire)",
        TierListCategory.Easy => "var(--rarity-gold)",
        TierListCategory.Medium => "var(--rarity-emerald)",
        TierListCategory.Hard => "var(--rarity-silver)",
        TierListCategory.VeryHard => "var(--rarity-common)",
        _ => "var(--diff-unrecorded)"
    };

    public static string PlateColor(PhoenixPlate? plate) =>
        plate == null
            ? "var(--plate-none)"
            : $"var(--plate-{plate.Value.GetShorthand().ToLowerInvariant()})";

    public static string GradeColor(PhoenixLetterGrade grade) => grade switch
    {
        PhoenixLetterGrade.SSSPlus => "var(--plate-pg)",
        PhoenixLetterGrade.SSS => "var(--plate-ug)",
        PhoenixLetterGrade.SSPlus => "var(--plate-eg)",
        PhoenixLetterGrade.SS => "var(--plate-eg)",
        PhoenixLetterGrade.SPlus => "var(--plate-sg)",
        PhoenixLetterGrade.S => "var(--plate-sg)",
        PhoenixLetterGrade.AAAPlus => "var(--plate-mg)",
        PhoenixLetterGrade.AAA => "var(--plate-tg)",
        PhoenixLetterGrade.AAPlus => "var(--plate-fg)",
        PhoenixLetterGrade.AA => "var(--plate-fg)",
        PhoenixLetterGrade.APlus => "var(--plate-rg)",
        PhoenixLetterGrade.A => "var(--plate-rg)",
        _ => "var(--grade-sub-a)"
    };

    public static string SlotColor(LegacySlot? slot) => $"var(--slot-{SlotSlug(slot)})";

    internal static string SlotSlug(LegacySlot? slot) => slot switch
    {
        LegacySlot.Easy => "easy",
        LegacySlot.Normal or LegacySlot.AnotherNormal => "normal",
        LegacySlot.Hard or LegacySlot.AnotherHard => "hard",
        LegacySlot.Crazy or LegacySlot.AnotherCrazy => "crazy",
        LegacySlot.Freestyle or LegacySlot.AnotherFreestyle => "freestyle",
        LegacySlot.Nightmare or LegacySlot.AnotherNightmare => "nightmare",
        LegacySlot.Practice => "practice",
        LegacySlot.Another => "another",
        _ => "neutral"
    };

    internal static string DifficultySlug(TierListCategory category) => category switch
    {
        TierListCategory.Overrated => "overrated",
        TierListCategory.VeryEasy => "very-easy",
        TierListCategory.Easy => "easy",
        TierListCategory.Medium => "medium",
        TierListCategory.Hard => "hard",
        TierListCategory.VeryHard => "very-hard",
        TierListCategory.Underrated => "underrated",
        _ => "unrecorded"
    };

    public static string JudgmentColor(Judgment judgment) =>
        $"var(--judg-{judgment.ToString().ToLowerInvariant()})";

    public static string LifeRainbow => "var(--life-rainbow)";

    public static string LifeOverflow => "var(--life-overflow)";

    public static string LifeDanger => "var(--life-danger)";

    public static string HardmodeMark => "var(--hard-mark)";

    public static string EasyMark => "var(--easy-mark)";

    public static string StepPanelColor(int panel) => (panel % 5) switch
    {
        2 => "var(--panel-center)",
        1 or 3 => "var(--panel-upper)",
        _ => "var(--panel-lower)"
    };

    public static string FootColor(bool isLeft) => isLeft ? "var(--foot-l)" : "var(--foot-r)";

    public static string QuantColor(int quant) => quant switch
    {
        4 => "var(--quant-4)",
        8 => "var(--quant-8)",
        12 => "var(--quant-12)",
        16 => "var(--quant-16)",
        _ => "var(--quant-other)"
    };

    public static string StepPassPin => "var(--step-pass)";

    public static string StepWalkOff => "var(--step-walkoff)";

    public static string StepYou => "var(--step-you)";

    public static string SpeedColor(int band) => $"var(--speed-{Math.Clamp(band, 0, 4) + 1})";

    public const string ScoreGlowClass = "rarity-glow-2";

    public const string ScoreGlowCloserClass = "score-glow-closer";

    public static ScoreStyle ScoreStyleFor(PeerStanding? standing, GradeProgress? progress,
        ScoreColorSettings settings)
    {
        var measured = standing is { HasCohort: true };
        var percentile = measured ? standing!.Percentile!.Value : 0;
        var isPerfectGame = progress is { IsPerfectGame: true };
        var token = settings.System switch
        {
            ScoreColorSystem.JudgementSpectrum => measured ? CssVar(BandFor(percentile)) : string.Empty,
            ScoreColorSystem.Classic => measured ? ClassicToken(percentile) : string.Empty,
            ScoreColorSystem.GradeMetals => measured ? GradeMetalToken(percentile) : string.Empty,
            ScoreColorSystem.Podium => measured ? PodiumToken(standing!.Place) : string.Empty,
            ScoreColorSystem.SingleHue => measured ? HueToken(percentile) : string.Empty,
            ScoreColorSystem.ResultScreen => measured ? ResultScreenToken(percentile) : string.Empty,
            ScoreColorSystem.ThreeSteps => measured ? ThreeStepToken(percentile) : string.Empty,
            ScoreColorSystem.ActualGrade => progress is { } actual ? GradeColor(actual.Grade) : string.Empty,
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
            ? new ScoreStyle(color, ScoreGlowCloserClass, CloserGlow(near))
            : new ScoreStyle(color, ScoreGlowClass, string.Empty);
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
        < .25 => JudgmentColor(Judgment.Miss),
        < .50 => JudgmentColor(Judgment.Bad),
        < .75 => JudgmentColor(Judgment.Good),
        < .90 => JudgmentColor(Judgment.Great),
        _ => JudgmentColor(Judgment.Perfect)
    };

    private static string ThreeStepToken(double percentile) => percentile switch
    {
        < .50 => string.Empty,
        < .90 => "var(--rarity-gold)",
        _ => "var(--rarity-sapphire)"
    };

    public static PopulationScale ScaleFrom(IEnumerable<int> population) => new(population);

    public sealed class PopulationScale
    {
        private readonly int[] _sorted;

        internal PopulationScale(IEnumerable<int> population)
        {
            _sorted = population.Where(v => v != 0).OrderBy(v => v).ToArray();
        }

        public string GetColor(int value)
        {
            if (value <= 0 || _sorted.Length == 0) return CssVar(RarityBand.Common);
            var upper = _sorted.Length;
            var lower = 0;
            while (lower < upper)
            {
                var mid = (lower + upper) / 2;
                if (_sorted[mid] <= value) lower = mid + 1;
                else upper = mid;
            }

            return CssVar(BandFor(lower / (double)_sorted.Length));
        }
    }
}

public readonly record struct ScoreStyle(string Style, string GlowClass, string GlowStyle)
{
    public static ScoreStyle Plain { get; } = new(string.Empty, string.Empty, string.Empty);
}
