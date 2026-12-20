using MudBlazor;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Web.Services.Theming;

public sealed record MixPalette(
    string Background,
    string Surface,
    string SurfaceMuted,
    string Nav,
    string Primary,
    string PrimaryContrast,
    string Secondary,
    string Accent,
    string Ink,
    string InkMuted,
    string Glow,
    string ChartSingles,
    string ChartDoubles,
    RarityRamp Rarity)
{
    public const string Error = "#C72020";
    public const string Success = "#6EDE7F";
    public const string Warning = "#FFC433";

    public const string HardmodeMark = "#FF3B3B";

    public const string EasyMark = "#2EF2A8";

    public const string SuccessContrast = "#08260E";
    public const string WarningContrast = "#2B1D00";

    public const string Info = "#2196F3";
}

public sealed record RarityRamp(
    string Common,
    string Silver,
    string Emerald,
    string Gold,
    string Sapphire,
    string Prism);

public static class MixThemes
{
    public const string OverrideSettingKey = "Universal__ThemeOverride";

    public const string MatchMixValue = "MatchMix";

    public static readonly MixEnum[] ThemedMixes =
        { MixEnum.XX, MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade };

    private static readonly string[] DisplayFontStack =
    {
        "Barlow Condensed", "Malgun Gothic", "Yu Gothic UI", "Apple SD Gothic Neo", "Hiragino Sans",
        "sans-serif"
    };

    private static readonly MixPalette XX = new(
        Background: "#0B0714",
        Surface: "#171029",
        SurfaceMuted: "#221A38",
        Nav: "#140C24",
        Primary: "#FF2FA0",
        PrimaryContrast: "#FFFFFF",
        Secondary: "#35C8FF",
        Accent: "#FFD91C",
        Ink: "#F2E9F5",
        InkMuted: "#A99BB8",
        Glow: "rgba(53, 200, 255, .40)",
        ChartSingles: "#FF2FA0",
        ChartDoubles: "#3B9EFF",
        Rarity: new RarityRamp(
            Common: "#958CA6",
            Silver: "#D5CDE3",
            Emerald: "#2ECC40",
            Gold: "#FFD91C",
            Sapphire: "#3B9EFF",
            Prism: "#F0E9FF"));

    private static readonly MixPalette Phoenix = new(
        Background: "#070B15",
        Surface: "#161E2C",
        SurfaceMuted: "#1E2A3D",
        Nav: "#0D1626",
        Primary: "#3FA9F5",
        PrimaryContrast: "#06101C",
        Secondary: "#FF6B35",
        Accent: "#FFD24A",
        Ink: "#E9EFF7",
        InkMuted: "#93A3B8",
        Glow: "rgba(63, 169, 245, .40)",
        ChartSingles: "#FF6B35",
        ChartDoubles: "#38B6FF",
        Rarity: new RarityRamp(
            Common: "#8B98A9",
            Silver: "#CBD5E1",
            Emerald: "#3FD35A",
            Gold: "#FFD24A",
            Sapphire: "#38B6FF",
            Prism: "#9BE9FF"));

    private static readonly MixPalette Phoenix2 = new(
        Background: "#060D08",
        Surface: "#14201A",
        SurfaceMuted: "#1C2B22",
        Nav: "#0B1810",
        Primary: "#4FE33F",
        PrimaryContrast: "#06130A",
        Secondary: "#2BC1D8",
        Accent: "#E93CF2",
        Ink: "#EAF5EC",
        InkMuted: "#9AB3A3",
        Glow: "rgba(79, 227, 63, .40)",
        ChartSingles: "#E93CF2",
        ChartDoubles: "#29C9F7",
        Rarity: new RarityRamp(
            Common: "#8FA396",
            Silver: "#CBDCD0",
            Emerald: "#46D838",
            Gold: "#FFC72E",
            Sapphire: "#29C9F7",
            Prism: "#E9FFD9"));

    private const string RiseYellowHex = "#FFC61A";

    private static readonly MixPalette Rise = new(
        Background: "#0E0F16",
        Surface: "#1A1C27",
        SurfaceMuted: "#252838",
        Nav: "#12131D",
        Primary: RiseYellowHex,
        PrimaryContrast: "#1B1400",
        Secondary: "#FF3D8A",
        Accent: "#45D5FF",
        Ink: "#F4F2F8",
        InkMuted: "#A6A5B8",
        Glow: "rgba(255, 198, 26, .40)",
        ChartSingles: "#FF5A4E",
        ChartDoubles: "#4C8DFF",
        Rarity: new RarityRamp(
            Common: "#9C9AA8",
            Silver: "#DAD8E0",
            Emerald: "#3EDC5F",
            Gold: RiseYellowHex,
            Sapphire: "#45A8FF",
            Prism: "#FFF3C4"));

    private static readonly MixPalette RiseArcade = new(
        Background: "#05061A",
        Surface: "#10143A",
        SurfaceMuted: "#192050",
        Nav: "#090C2C",
        Primary: "#5AC5DE",
        PrimaryContrast: "#061219",
        Secondary: RiseYellowHex,
        Accent: "#B48CFF",
        Ink: "#EEF0FA",
        InkMuted: "#98A2C8",
        Glow: "rgba(90, 197, 222, .40)",
        ChartSingles: "#FF4B3A",
        ChartDoubles: "#7CE23A",
        Rarity: new RarityRamp(
            Common: "#8E95B3",
            Silver: "#D0D7EA",
            Emerald: "#3ED36A",
            Gold: RiseYellowHex,
            Sapphire: "#5AC5DE",
            Prism: "#E6F4FF"));

    private static readonly IReadOnlyDictionary<MixEnum, MudTheme> Themes =
        ThemedMixes.ToDictionary(m => m, m => Build(PaletteFor(m)));

    public static MixPalette PaletteFor(MixEnum mix) => mix switch
    {
        MixEnum.XX => XX,
        MixEnum.Phoenix2 => Phoenix2,
        MixEnum.Rise => Rise,
        MixEnum.RiseArcade => RiseArcade,
        _ => Phoenix
    };

    public static MudTheme ThemeFor(MixEnum mix) =>
        Themes.TryGetValue(mix, out var theme) ? theme : Themes[MixEnum.Phoenix];

    public static MixEnum ResolveThemeMix(string? overrideSetting, MixEnum currentMix) =>
        Enum.TryParse<MixEnum>(overrideSetting, out var mix) && ThemedMixes.Contains(mix)
            ? mix
            : currentMix;

    public static string CssClassFor(MixEnum mix) => mix switch
    {
        MixEnum.XX => "theme-xx",
        MixEnum.Phoenix2 => "theme-phoenix2",
        MixEnum.Rise => "theme-rise",
        MixEnum.RiseArcade => "theme-rise-arcade",
        _ => "theme-phoenix"
    };

    private static readonly IReadOnlyDictionary<TierListCategory, string> DifficultyColors =
        new Dictionary<TierListCategory, string>
        {
            [TierListCategory.Overrated] = "#00ACC1",
            [TierListCategory.VeryEasy] = "#43A047",
            [TierListCategory.Easy] = "#7CB342",
            [TierListCategory.Medium] = "#FDD835",
            [TierListCategory.Hard] = "#FB8C00",
            [TierListCategory.VeryHard] = "#E53935",
            [TierListCategory.Underrated] = "#8E24AA",
            [TierListCategory.Unrecorded] = "#757575"
        };

    private const string PgHex = "#7FC7EF";
    private const string UgHex = "#62B4E8";
    private const string EgHex = "#F2C233";
    private const string SgHex = "#EDBB2E";
    private const string MgHex = "#D9DDE1";
    private const string TgHex = "#C4C9CE";
    private const string FgHex = "#DE863A";
    private const string RgHex = "#CE6A2E";
    private const string SubAGradeHex = "#34BE6A";
    private const string UnpassedGradeHex = "#5E5866";

    private static readonly IReadOnlyDictionary<PhoenixPlate, string> PlateColors =
        new Dictionary<PhoenixPlate, string>
        {
            [PhoenixPlate.PerfectGame] = PgHex,
            [PhoenixPlate.UltimateGame] = UgHex,
            [PhoenixPlate.ExtremeGame] = EgHex,
            [PhoenixPlate.SuperbGame] = SgHex,
            [PhoenixPlate.MarvelousGame] = MgHex,
            [PhoenixPlate.TalentedGame] = TgHex,
            [PhoenixPlate.FairGame] = FgHex,
            [PhoenixPlate.RoughGame] = RgHex
        };

    private const string PlateNoneColor = "#8E24AA";

    private static readonly IReadOnlyDictionary<BadgeCategory, string> BadgeCategoryColors =
        new Dictionary<BadgeCategory, string>
        {
            [BadgeCategory.Brackets] = "#1976D2",
            [BadgeCategory.Twists] = "#F57C00",
            [BadgeCategory.StaminaAndRuns] = "#D32F2F",
            [BadgeCategory.Tech] = "#7B1FA2",
            [BadgeCategory.DoublesTech] = "#388E3C"
        };

    private const string GeometryHex = "#26C6DA";

    private const string SpikeHex = "#FB8C00";
    private const string SpikeInkHex = "#FFB74D";

    private static readonly IReadOnlyDictionary<string, string> SlotColors =
        new Dictionary<string, string>
        {
            ["easy"] = "#FDD835",
            ["normal"] = "#42A5F5",
            ["hard"] = "#FB8C00",
            ["crazy"] = "#E53935",
            ["freestyle"] = "#43A047",
            ["nightmare"] = "#8E24AA",
            ["practice"] = "#9E9E9E",
            ["another"] = "#00ACC1",
            ["neutral"] = "#90A4AE"
        };

    private static readonly IReadOnlyDictionary<string, string> BrandColors =
        new Dictionary<string, string>
        {
            ["discord"] = "#5865F2",
            ["google"] = "#4285F4",
            ["piugame"] = "#C4302B"
        };

    public static string DifficultyHex(TierListCategory category)
    {
        return DifficultyColors[category];
    }

    public static string PumbilityHex(MixEnum mix, TierListCategory category)
    {
        var rarity = PaletteFor(mix).Rarity;
        return category switch
        {
            TierListCategory.Overrated => rarity.Prism,
            TierListCategory.VeryEasy => rarity.Sapphire,
            TierListCategory.Easy => rarity.Gold,
            TierListCategory.Medium => rarity.Emerald,
            TierListCategory.Hard => rarity.Silver,
            TierListCategory.VeryHard => rarity.Common,
            _ => DifficultyHex(TierListCategory.Unrecorded)
        };
    }

    public static string RarityHex(MixEnum mix, RarityBand band)
    {
        var rarity = PaletteFor(mix).Rarity;
        return band switch
        {
            RarityBand.Common => rarity.Common,
            RarityBand.Silver => rarity.Silver,
            RarityBand.Emerald => rarity.Emerald,
            RarityBand.Gold => rarity.Gold,
            RarityBand.Sapphire => rarity.Sapphire,
            _ => rarity.Prism
        };
    }

    private static readonly IReadOnlyDictionary<string, string> GradeColors =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["SSS+"] = PgHex, ["SSS"] = UgHex,
            ["SS+"] = EgHex, ["SS"] = EgHex, ["S+"] = SgHex, ["S"] = SgHex,
            ["AAA+"] = MgHex, ["AAA"] = TgHex,
            ["AA+"] = FgHex, ["AA"] = FgHex, ["A+"] = RgHex, ["A"] = RgHex,
            ["B"] = SubAGradeHex, ["C"] = SubAGradeHex, ["D"] = SubAGradeHex, ["F"] = SubAGradeHex
        };

    private const string SinglesTypeHex = "#C83A32";
    private const string DoublesTypeHex = "#33A653";
    private const string CoOpTypeHex = "#D9A82E";

    private static readonly string[] ClassicRampColors =
        { "#8B98A9", "#E9EFF7", "#4ADE80", "#4F9DFF", "#B47CFF", "#FF9A3C", "#FF5FA2" };

    private static readonly IReadOnlyDictionary<MixEnum, string[]> HueRampColors =
        new Dictionary<MixEnum, string[]>
        {
            [MixEnum.XX] = new[] { "#6E5573", "#9A6A9E", "#FF2FA0", "#FF6FBF", "#FFA8D8", "#FFE0F1" },
            [MixEnum.Phoenix] = new[] { "#55677A", "#6C8CAE", "#3FA9F5", "#7CC4FF", "#B3DEFF", "#E6F5FF" },
            [MixEnum.Phoenix2] = new[] { "#5D7A62", "#6FA274", "#4FE33F", "#8CEF80", "#C2F7BB", "#EAFFE6" },
            [MixEnum.Rise] = new[] { "#7A6A3A", "#A88F3E", RiseYellowHex, "#FFD65A", "#FFE79A", "#FFF6D6" },
            [MixEnum.RiseArcade] = new[] { "#4A6E7A", "#5D93A6", "#5AC5DE", "#8CD9EA", "#BDEAF3", "#E8F8FC" }
        };

    public static string ClassicHex(int rung) =>
        ClassicRampColors[Math.Clamp(rung, 0, ClassicRampColors.Length - 1)];

    public static string HueHex(MixEnum mix, int rung)
    {
        var ramp = HueRampColors.TryGetValue(mix, out var found) ? found : HueRampColors[MixEnum.Phoenix];
        return ramp[Math.Clamp(rung, 0, ramp.Length - 1)];
    }

    private static readonly IReadOnlyDictionary<Judgment, string> JudgmentColors =
        new Dictionary<Judgment, string>
        {
            [Judgment.Perfect] = "#4DC3FF",
            [Judgment.Great] = "#43D96B",
            [Judgment.Good] = "#FFC94A",
            [Judgment.Bad] = "#C070FF",
            [Judgment.Miss] = "#E8385A"
        };

    private static readonly string[] LifeRainbowStops =
        { "#FF4D4D", "#FF9A3C", "#FFD24A", "#4FE33F", "#29C9F7", "#3FA9F5", "#B36BFF" };

    private const string LifeOverflowHex = "#7FB3D5";

    private static readonly string[] SpeedBandColors =
        { "#B36BFF", "#3FA9F5", "#4FE33F", "#FF9A3C", "#FF4D4D" };

    public static string SpeedBandHex(int band) => SpeedBandColors[Math.Clamp(band, 0, SpeedBandColors.Length - 1)];

    public static string? SkillClassHex(string categoryClass)
    {
        if (categoryClass.Contains("badgecat-brackets")) return BadgeCategoryColors[BadgeCategory.Brackets];
        if (categoryClass.Contains("badgecat-twists")) return BadgeCategoryColors[BadgeCategory.Twists];
        if (categoryClass.Contains("badgecat-staminaandruns"))
            return BadgeCategoryColors[BadgeCategory.StaminaAndRuns];
        if (categoryClass.Contains("badgecat-doublestech")) return BadgeCategoryColors[BadgeCategory.DoublesTech];
        if (categoryClass.Contains("badgecat-tech")) return BadgeCategoryColors[BadgeCategory.Tech];
        if (categoryClass.Contains("chip-speed-slow")) return SpeedBandHex(0);
        if (categoryClass.Contains("chip-speed-mid")) return SpeedBandHex(2);
        if (categoryClass.Contains("chip-speed-fast")) return SpeedBandHex(SpeedBandColors.Length - 1);
        if (categoryClass.Contains("chip-spike")) return SpikeHex;
        if (categoryClass.Contains("chip-geometry")) return GeometryHex;
        return null;
    }

    public static string JudgmentHex(Judgment judgment) => JudgmentColors[judgment];

    public static string GradeHex(string gradeName) =>
        GradeColors.TryGetValue(gradeName, out var hex) ? hex : UnpassedGradeHex;

    public static string GradeVar(PhoenixLetterGrade grade) => $"var(--grade-{GradeSlug(grade)})";

    public static bool ShareGradeMetal(PhoenixLetterGrade left, PhoenixLetterGrade right) =>
        GradeHex(left.GetName()) == GradeHex(right.GetName());

    private static string GradeSlug(PhoenixLetterGrade grade) => grade.ToString().ToLowerInvariant();

    public static string PlayerTypeHex(RecapPlayerType type) => type switch
    {
        RecapPlayerType.PassPusher => FgHex,
        RecapPlayerType.PassRefiner => MgHex,
        RecapPlayerType.BalancedPlayer => SgHex,
        RecapPlayerType.Competitive => UgHex,
        _ => PgHex
    };

    public static string PlateHex(string plateShorthand) =>
        PlateColors[PhoenixPlateHelperMethods.ParseShorthand(plateShorthand)];

    public static string ChartTypeHex(ChartType type) => type.Category() switch
    {
        ChartTypeCategory.Double => DoublesTypeHex,
        ChartTypeCategory.CoOp => CoOpTypeHex,
        _ => SinglesTypeHex
    };

    public static string UnpassedHex => UnpassedGradeHex;

    private const string StepPanelUpperHex = "#FF4D5E";
    private const string StepPanelLowerHex = "#3FA9FF";
    private const string StepPanelCenterHex = "#FFD23F";
    private const string StepFootLeftHex = "#40C9B5";
    private const string StepFootRightHex = "#FF7BAC";
    private const string StepQuant4Hex = "#FF5252";
    private const string StepQuant8Hex = "#4D8DFF";
    private const string StepQuant12Hex = "#B14DFF";
    private const string StepQuant16Hex = "#FFD23F";
    private const string StepQuantOtherHex = "#34D399";
    private const string StepPassPinHex = "#B18CFF";
    private const string StepWalkOffHex = "#E8A33D";
    private const string StepYouHex = "#FFD166";

    private static readonly string[] SeriesPalette =
    {
        "#38BDF8", "#E879F9", "#F5A524", "#34D399", "#F43F5E", "#A78BFA", "#22D3EE", "#FB923C"
    };

    public static string SeriesHex(int index) =>
        SeriesPalette[((index % SeriesPalette.Length) + SeriesPalette.Length) % SeriesPalette.Length];

    public static string CssVariablesFor(MixEnum mix)
    {
        var p = PaletteFor(mix);
        var difficulty = string.Join("\n", DifficultyColors.Select(kv =>
            $"    --diff-{ThemeScales.DifficultySlug(kv.Key)}: {kv.Value};"));
        var plates = string.Join("\n", PlateColors.Select(kv =>
            $"    --plate-{kv.Key.GetShorthand().ToLowerInvariant()}: {kv.Value};"))
            + $"\n    --plate-none: {PlateNoneColor};"
            + $"\n    --grade-sub-a: {SubAGradeHex};"
            + "\n" + string.Join("\n", SlotColors.Select(kv => $"    --slot-{kv.Key}: {kv.Value};"));
        var archetypes = string.Join("\n", Enum.GetValues<RecapPlayerType>().Select(type =>
            $"    --ptype-{(int)type + 1}: {PlayerTypeHex(type)};"));
        var badgeCategories = string.Join("\n", BadgeCategoryColors.Select(kv =>
            $"    --badgecat-{kv.Key.ToString().ToLowerInvariant()}: {kv.Value};"))
                              + $"\n    --spike: {SpikeHex};\n    --spike-ink: {SpikeInkHex};"
                              + $"\n    --geometry-chip: {GeometryHex};";
        var brands = string.Join("\n", BrandColors.Select(kv =>
            $"    --brand-{kv.Key}: {kv.Value};"));
        var chartTypes = $"    --type-singles: {SinglesTypeHex};\n" +
                         $"    --type-doubles: {DoublesTypeHex};\n" +
                         $"    --type-coop: {CoOpTypeHex};";
        var grades = string.Join("\n", Enum.GetValues<PhoenixLetterGrade>()
                         .Select(g => $"    --grade-{GradeSlug(g)}: {GradeHex(g.GetName())};")) +
                     $"\n    --unplayed-grade: {UnpassedGradeHex};";
        var judgments = string.Join("\n", JudgmentColors.Select(kv =>
            $"    --judg-{kv.Key.ToString().ToLowerInvariant()}: {kv.Value};"));
        var hardmode = $"    --hard-mark: {MixPalette.HardmodeMark};\n    --easy-mark: {MixPalette.EasyMark};";
        var lifeStops = string.Join("\n", LifeRainbowStops.Select((hex, i) =>
            $"    --life-r{i + 1}: {hex};"));
        var lifeRainbow = "    --life-rainbow: linear-gradient(90deg, " + string.Join(", ",
            LifeRainbowStops.Select((_, i) =>
                $"var(--life-r{i + 1}) {RainbowStopPercent(i)}%")) + ");";
        var life = $"{lifeStops}\n{lifeRainbow}\n" +
                   $"    --life-overflow: {LifeOverflowHex};\n" +
                   $"    --life-danger: {JudgmentColors[Judgment.Miss]};";
        var speed = string.Join("\n", SpeedBandColors.Select((hex, i) => $"    --speed-{i + 1}: {hex};"));
        var hueRamp = HueRampColors.TryGetValue(mix, out var hue) ? hue : HueRampColors[MixEnum.Phoenix];
        var scoreLadders = string.Join("\n", ClassicRampColors.Select((hex, i) => $"    --classic-{i + 1}: {hex};"))
                           + "\n" + string.Join("\n", hueRamp.Select((hex, i) => $"    --hue-{i + 1}: {hex};"));
        var stepChart =
            $"    --panel-upper: {StepPanelUpperHex};\n" +
            $"    --panel-lower: {StepPanelLowerHex};\n" +
            $"    --panel-center: {StepPanelCenterHex};\n" +
            $"    --foot-l: {StepFootLeftHex};\n" +
            $"    --foot-r: {StepFootRightHex};\n" +
            $"    --quant-4: {StepQuant4Hex};\n" +
            $"    --quant-8: {StepQuant8Hex};\n" +
            $"    --quant-12: {StepQuant12Hex};\n" +
            $"    --quant-16: {StepQuant16Hex};\n" +
            $"    --quant-other: {StepQuantOtherHex};\n" +
            $"    --step-pass: {StepPassPinHex};\n" +
            $"    --step-walkoff: {StepWalkOffHex};\n" +
            $"    --step-you: {StepYouHex};";
        return $@":root {{
    --mix-bg: {p.Background};
    --mix-surface: {p.Surface};
    --mix-surface-muted: {p.SurfaceMuted};
    --mix-nav: {p.Nav};
    --mix-primary: {p.Primary};
    --mix-primary-contrast: {p.PrimaryContrast};
    --mix-secondary: {p.Secondary};
    --mix-accent: {p.Accent};
    --mix-ink: {p.Ink};
    --mix-ink-muted: {p.InkMuted};
    --mix-glow: {p.Glow};
    --chart-singles: {p.ChartSingles};
    --chart-doubles: {p.ChartDoubles};
    --rarity-common: {p.Rarity.Common};
    --rarity-silver: {p.Rarity.Silver};
    --rarity-emerald: {p.Rarity.Emerald};
    --rarity-gold: {p.Rarity.Gold};
    --rarity-sapphire: {p.Rarity.Sapphire};
    --rarity-prism: {p.Rarity.Prism};
{difficulty}
{plates}
{archetypes}
{badgeCategories}
{brands}
{chartTypes}
{grades}
{hardmode}
{judgments}
{life}
{speed}
{scoreLadders}
{stepChart}
}}";
    }

    private static int RainbowStopPercent(int index) =>
        new[] { 0, 17, 33, 52, 70, 85, 100 }[index];

    private static MudTheme Build(MixPalette p)
    {
        return new MudTheme
        {
            PaletteLight = new PaletteLight
            {
                Primary = p.Primary,
                PrimaryContrastText = p.PrimaryContrast,
                Secondary = p.Secondary,
                SecondaryContrastText = p.PrimaryContrast,
                Tertiary = p.Accent,
                Error = MixPalette.Error,
                Success = MixPalette.Success,
                SuccessContrastText = MixPalette.SuccessContrast,
                Warning = MixPalette.Warning,
                WarningContrastText = MixPalette.WarningContrast,
                TextPrimary = p.Ink,
                TextSecondary = p.InkMuted,
                ActionDefault = p.Ink,
                ActionDisabled = "#d3d3d3",
                TextDisabled = "#d3d3d3",
                Background = p.Background,
                BackgroundGray = p.SurfaceMuted,
                Surface = p.Surface,
                AppbarBackground = p.Nav,
                AppbarText = p.Ink,
                DrawerBackground = p.Nav,
                DrawerIcon = p.Ink,
                DrawerText = p.Ink
            },
            PaletteDark = new PaletteDark
            {
                Primary = p.Primary,
                PrimaryContrastText = p.PrimaryContrast,
                Secondary = p.Secondary,
                SecondaryContrastText = p.PrimaryContrast,
                Tertiary = p.Accent,
                Error = MixPalette.Error,
                Success = MixPalette.Success,
                SuccessContrastText = MixPalette.SuccessContrast,
                Warning = MixPalette.Warning,
                WarningContrastText = MixPalette.WarningContrast,
                TextPrimary = p.Ink,
                TextSecondary = p.InkMuted,
                ActionDefault = p.Ink,
                ActionDisabled = "#d3d3d3",
                TextDisabled = "#d3d3d3",
                Background = p.Background,
                BackgroundGray = p.SurfaceMuted,
                Surface = p.Surface,
                AppbarBackground = p.Nav,
                AppbarText = p.Ink,
                DrawerBackground = p.Nav,
                DrawerIcon = p.Ink,
                DrawerText = p.Ink
            },
            Typography = new Typography
            {
                H1 = new H1Typography { FontFamily = DisplayFontStack },
                H2 = new H2Typography { FontFamily = DisplayFontStack },
                H3 = new H3Typography { FontFamily = DisplayFontStack },
                H4 = new H4Typography { FontFamily = DisplayFontStack },
                H5 = new H5Typography { FontFamily = DisplayFontStack },
                H6 = new H6Typography { FontFamily = DisplayFontStack }
            }
        };
    }
}
