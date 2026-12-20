namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartIdentityRecord(Guid ChartId, IReadOnlyList<IdentityChipRecord> Chips);

[ExcludeFromCodeCoverage]
public sealed record IdentityChipRecord(
    IdentityChipKind Kind,
    IdentityTier Tier,
    string Badge,
    string DisplayName,
    BadgeCategory? Family,
    decimal? Detail,
    IReadOnlyList<IdentityChipBadge>? Badges = null);

[ExcludeFromCodeCoverage]
public sealed record IdentityChipBadge(string Badge, string DisplayName, BadgeCategory? Family);

public enum IdentityTier
{
    Identity,

    Feature
}

public enum IdentityChipKind
{
    Width,

    Twist,

    Speed,

    Holds,

    LongestRun,

    Unique,

    Core,

    Spike,

    HardSection,

    Fallback
}
