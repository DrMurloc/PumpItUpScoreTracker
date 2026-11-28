using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.HomePage.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HomePageRecord(Guid Id, Name Name, int Ordinal, bool IsDefault, MixEnum? DefaultMix,
    IReadOnlyList<HomePageWidgetRecord> Widgets)
{
    public const int MaxPagesPerUser = 8;
    public const int MaxWidgetsPerPage = 10;
    public const int MaxNameLength = 64;
}

[ExcludeFromCodeCoverage]
public sealed record HomePageWidgetRecord(Guid Id, string WidgetType, string? Title, int Ordinal,
    string SizePreset, string ConfigJson, int ConfigVersion)
{
    public const int MaxTypeLength = 64;
    public const int MaxTitleLength = 64;
    public const int MaxSizeLength = 8;
    public const int MaxConfigLength = 2000;
}

[ExcludeFromCodeCoverage]
public sealed record HomePageWidgetSpec(string WidgetType, string? Title, string SizePreset,
    string ConfigJson, int ConfigVersion);
