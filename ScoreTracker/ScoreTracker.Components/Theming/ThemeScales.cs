using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components.Theming;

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

    internal static string? TierColorOf(TierColor tier) => tier switch
    {
        TierColor.None => null,
        TierColor.Highest => CssVar(RarityBand.Prism),
        TierColor.VeryHigh => CssVar(RarityBand.Sapphire),
        TierColor.High => CssVar(RarityBand.Gold),
        TierColor.Average => CssVar(RarityBand.Emerald),
        TierColor.Low => CssVar(RarityBand.Silver),
        TierColor.VeryLow or TierColor.Lowest => CssVar(RarityBand.Common),
        _ => Enum.TryParse<TierListCategory>(tier.ToString(), out var difficulty)
            ? DifficultyColor(difficulty)
            : $"var(--grade-{tier.ToString().ToLowerInvariant()})"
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

    public static string DifficultySlug(TierListCategory category) => category switch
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
