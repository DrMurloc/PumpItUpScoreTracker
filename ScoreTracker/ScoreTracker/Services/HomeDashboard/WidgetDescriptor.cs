using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services.HomeDashboard;

public enum WidgetCategory
{
    Play,
    Progress,
    Compete,
    Utility
}

public readonly record struct SizePreset(int Columns, int Rows)
{
    public static readonly SizePreset OneByOne = new(1, 1);
    public static readonly SizePreset TwoByOne = new(2, 1);
    public static readonly SizePreset ThreeByOne = new(3, 1);
    public static readonly SizePreset FourByOne = new(4, 1);
    public static readonly SizePreset OneByTwo = new(1, 2);
    public static readonly SizePreset OneByThree = new(1, 3);
    public static readonly SizePreset TwoByTwo = new(2, 2);
    public static readonly SizePreset ThreeByTwo = new(3, 2);
    public static readonly SizePreset FourByTwo = new(4, 2);
    public static readonly SizePreset TwoByThree = new(2, 3);
    public static readonly SizePreset ThreeByThree = new(3, 3);

    public string Token => $"{Columns}x{Rows}";

    public static SizePreset? TryParse(string? token)
    {
        if (token == null) return null;
        var parts = token.Split('x');
        if (parts.Length != 2
            || !int.TryParse(parts[0], out var columns) || columns is < 1 or > 4
            || !int.TryParse(parts[1], out var rows) || rows is < 1 or > 3)
            return null;
        return new SizePreset(columns, rows);
    }
}

public sealed record WidgetDrawerPreset(string NameKey, string DescriptionKey, string ConfigJson);

public sealed record WidgetDescriptor(
    string TypeId,
    string NameKey,
    string DescriptionKey,
    WidgetCategory Category,
    string Icon,
    IReadOnlyList<SizePreset> SupportedSizes,
    SizePreset DefaultSize,
    IReadOnlyList<MixEnum> SupportedMixes,
    Type RenderComponent,
    Type? ConfigComponent,
    Type? ConfigType = null,
    IReadOnlyList<WidgetDrawerPreset>? DrawerPresets = null,
    Func<string, string?>? DynamicNameKey = null,
    string? RefreshIcon = null,
    string? RefreshTitleKey = null,
    bool RefreshOnScoreImport = false,
    bool RefreshOnStatsUpdate = false,
    Func<string?, bool>? ShowRefresh = null);
