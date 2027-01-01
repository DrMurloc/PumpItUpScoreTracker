using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal static class PqlReadingOrder
{
    private static readonly IReadOnlyDictionary<MixEnum, int> Places = Enum.GetValues<MixEnum>()
        .OrderBy(mix => mix.IsBesideTheMainLine()).ThenByDescending(mix => mix.DisplayOrder())
        .Select((mix, place) => (mix, place)).ToDictionary(each => each.mix, each => each.place);

    public static int PlaceInReadingOrder(this MixEnum mix)
    {
        return Places[mix];
    }

    public static IEnumerable<MixEnum> InReadingOrder(this IEnumerable<MixEnum> mixes)
    {
        return mixes.InReadingOrder(mix => mix);
    }

    public static IEnumerable<T> InReadingOrder<T>(this IEnumerable<T> all, Func<T, MixEnum> mixOf)
    {
        return all.OrderBy(each => Places[mixOf(each)]);
    }
}
