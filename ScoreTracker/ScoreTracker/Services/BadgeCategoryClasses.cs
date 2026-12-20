using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Services;

public static class BadgeCategoryClasses
{
    public static string For(BadgeCategory? category)
    {
        return category == null
            ? string.Empty
            : $"badgecat-{category.Value.ToString().ToLowerInvariant()}";
    }
}
