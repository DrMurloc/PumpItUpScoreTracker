namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record TierListShareCard(
    string Title,
    string Subtitle,
    string Stamp,
    string AccentHex,
    string BackgroundHex,
    string SurfaceHex,
    string InkHex,
    string InkMutedHex,
    string LinkUrl,
    string? BubbleUrl,
    IReadOnlyList<TierListShareCard.Row> Rows,
    IReadOnlyList<TierListShareCard.LegendEntry>? Legend = null)
{
    [ExcludeFromCodeCoverage]
    public sealed record Row(string Name, string ColorHex, IReadOnlyList<Tile> Tiles);

    [ExcludeFromCodeCoverage]
    public sealed record Tile(string JacketUrl, string? GradeUrl, string? PlateUrl, string? BadgeHex,
        string? CornerLabel = null, string? CornerHex = null, TileOutline Outline = TileOutline.Dot,
        string? BubbleUrl = null, string? Caption = null, string? ScoreLabel = null, bool ScoreMuted = false,
        string? ExpectedGradeUrl = null, bool Glow = false, IReadOnlyList<SkillChip>? SkillChips = null,
        bool CompactMarks = false, string? BubbleGlowHex = null);

    [ExcludeFromCodeCoverage]
    public sealed record SkillChip(string Label, string Hex);

    [ExcludeFromCodeCoverage]
    public sealed record LegendEntry(string Label, string Hex, TileOutline Outline);
}

public enum TileOutline
{
    Dot,
    Solid,
    Dashed,
    Dotted
}
