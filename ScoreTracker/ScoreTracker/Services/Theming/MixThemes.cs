using MudBlazor;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Web.Services.Theming;

public static class MixThemes
{
    public const string OverrideSettingKey = "Universal__ThemeOverride";

    public const string MatchMixValue = "MatchMix";

    public static readonly MixEnum[] ThemedMixes = Palettes.ThemedMixes;

    private static readonly string[] DisplayFontStack =
    {
        "Barlow Condensed", "Malgun Gothic", "Yu Gothic UI", "Apple SD Gothic Neo", "Hiragino Sans",
        "sans-serif"
    };

    private static readonly MixPalette XXWithWhiteWords =
        Palettes.PaletteFor(MixEnum.XX) with { PrimaryContrast = "#FFFFFF" };

    private static readonly IReadOnlyDictionary<MixEnum, MudTheme> Themes =
        ThemedMixes.ToDictionary(m => m, m => Build(PaletteFor(m)));

    public static MixPalette PaletteFor(MixEnum mix) =>
        mix == MixEnum.XX ? XXWithWhiteWords : Palettes.PaletteFor(mix);

    public static MudTheme ThemeFor(MixEnum mix) =>
        Themes.TryGetValue(mix, out var theme) ? theme : Themes[MixEnum.Phoenix];

    public static MixEnum? PinnedBy(string? overrideSetting) =>
        Enum.TryParse<MixEnum>(overrideSetting, out var mix) && ThemedMixes.Contains(mix) ? mix : null;

    public static MixEnum ResolveThemeMix(string? overrideSetting, MixEnum currentMix) =>
        PinnedBy(overrideSetting) ?? currentMix;

    public static string CssClassFor(MixEnum mix) => mix switch
    {
        MixEnum.XX => "theme-xx",
        MixEnum.Phoenix2 => "theme-phoenix2",
        MixEnum.Rise => "theme-rise",
        MixEnum.RiseArcade => "theme-rise-arcade",
        _ => "theme-phoenix"
    };

    public static string CssVariablesFor(MixEnum mix) => Palettes.CssVariablesFor(mix, PaletteFor(mix));

    public static string DifficultyHex(TierListCategory category) => Palettes.DifficultyHex(category);

    public static string PumbilityHex(MixEnum mix, TierListCategory category) => Palettes.PumbilityHex(mix, category);

    public static string RarityHex(MixEnum mix, RarityBand band) => Palettes.RarityHex(mix, band);

    public static string ClassicHex(int rung) => Palettes.ClassicHex(rung);

    public static string HueHex(MixEnum mix, int rung) => Palettes.HueHex(mix, rung);

    public static string SpeedBandHex(int band) => Palettes.SpeedBandHex(band);

    public static string? SkillClassHex(string categoryClass) => Palettes.SkillClassHex(categoryClass);

    public static string JudgmentHex(Judgment judgment) => Palettes.JudgmentHex(judgment);

    public static string GradeHex(string gradeName) => Palettes.GradeHex(gradeName);

    public static string GradeVar(PhoenixLetterGrade grade) => Palettes.GradeVar(grade);

    public static bool ShareGradeMetal(PhoenixLetterGrade left, PhoenixLetterGrade right) =>
        Palettes.ShareGradeMetal(left, right);

    public static string PlayerTypeHex(RecapPlayerType type) => Palettes.PlayerTypeHex(type);

    public static string PlateHex(string plateShorthand) => Palettes.PlateHex(plateShorthand);

    public static string ChartTypeHex(ChartType type) => Palettes.ChartTypeHex(type);

    public static string UnpassedHex => Palettes.UnpassedHex;

    public static string SeriesHex(int index) => Palettes.SeriesHex(index);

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
