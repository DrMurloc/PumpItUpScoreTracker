namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartBadgeChipRecord(string Badge, string DisplayName, BadgeCategory? Category,
    bool Highlighted, decimal? Coverage);
