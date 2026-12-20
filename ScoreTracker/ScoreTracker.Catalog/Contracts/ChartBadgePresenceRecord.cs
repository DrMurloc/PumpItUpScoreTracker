namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ChartBadgePresenceRecord(string Badge, string DisplayName, BadgeCategory? Family,
    decimal Weight);
