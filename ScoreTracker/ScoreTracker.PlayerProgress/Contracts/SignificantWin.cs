using System.Diagnostics.CodeAnalysis;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SignificantWin(
    WinKind Kind,
    Guid? ChartId = null,
    string? ChartName = null,
    string? Difficulty = null,
    string? TitleName = null,
    double? RarityShare = null,
    int? Rank = null,
    int? Score = null,
    string? Detail = null,
    double? PoolValue = null);

public enum WinKind
{
    BigTitle,
    RareTitle,
    FolderComplete,
    FolderFirst,
    TopPumbility,
    PeerElite,
    NotablePg,

    FolderProgress,

    PumbilityLevelUp,

    PumbilityTitleSpan,

    HardmodeBoard,

    HardmodeTitle
}

[ExcludeFromCodeCoverage]
public static class PlayerHighlightSchema
{
    public const int CurrentVersion = 3;
}
