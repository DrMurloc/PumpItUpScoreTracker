namespace ScoreTracker.Components.Theming;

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
