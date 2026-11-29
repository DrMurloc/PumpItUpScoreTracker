namespace ScoreTracker.SharedKernel.Enums;

public enum ChartTypeCategory
{
    Single,
    Double,
    CoOp
}

public static class ChartTypeCategories
{
    public static bool TryParse(string? text, out ChartTypeCategory category)
    {
        return Enum.TryParse(text, true, out category) && Enum.IsDefined(category);
    }

    public static ChartTypeCategory Category(this ChartType type)
    {
        return type switch
        {
            ChartType.Single or ChartType.SinglePerformance => ChartTypeCategory.Single,
            ChartType.Double or ChartType.DoublePerformance or ChartType.HalfDouble =>
                ChartTypeCategory.Double,
            ChartType.CoOp => ChartTypeCategory.CoOp,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "This chart type has no category")
        };
    }

    public static IReadOnlyList<ChartType> TypesIn(this ChartTypeCategory category)
    {
        return AllTypesIn[category];
    }

    public static bool Includes(this ChartTypeCategory category, ChartType type)
    {
        return type.Category() == category;
    }

    public static IReadOnlyList<ChartTypeCategory> CategoriesFor(MixEnum mix)
    {
        var types = MixProfiles.For(mix).ChartTypes;
        return Ordered.Where(category => types.Any(type => category.Includes(type))).ToArray();
    }

    public static IReadOnlyList<ChartType> TypesOn(this ChartTypeCategory category, MixEnum mix)
    {
        return MixProfiles.For(mix).ChartTypes.Where(type => category.Includes(type)).OrderBy(t => t).ToArray();
    }

    public static ChartType HeadType(this ChartTypeCategory category)
    {
        return category switch
        {
            ChartTypeCategory.Single => ChartType.Single,
            ChartTypeCategory.Double => ChartType.Double,
            ChartTypeCategory.CoOp => ChartType.CoOp,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "This category has no type")
        };
    }

    public static ChartType TypeOn(this ChartTypeCategory category, MixEnum mix)
    {
        var types = category.TypesOn(mix);
        return types.Count == 0 ? category.HeadType() : types[0];
    }

    public static string GetShortHand(this ChartTypeCategory category)
    {
        return category.HeadType().GetShortHand();
    }

    private static readonly IReadOnlyList<ChartTypeCategory> Ordered = Enum.GetValues<ChartTypeCategory>();

    private static readonly IReadOnlyDictionary<ChartTypeCategory, IReadOnlyList<ChartType>> AllTypesIn =
        Enum.GetValues<ChartType>()
            .GroupBy(t => t.Category())
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ChartType>)g.OrderBy(t => t).ToArray());
}
