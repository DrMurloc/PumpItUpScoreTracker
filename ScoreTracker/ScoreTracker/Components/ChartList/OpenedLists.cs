using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.ChartList;

public sealed record OpenedList(ShownList List, UiDensity Density, MixNumbers? Numbers = null);

public sealed class OpenedLists(IMemoryCache cache)
{
    private static readonly TimeSpan UntilThePageIsLive = TimeSpan.FromMinutes(1);

    public Guid Keep(OpenedList list)
    {
        var id = Guid.NewGuid();
        cache.Set(KeyOf(id), list, UntilThePageIsLive);
        return id;
    }

    public OpenedList? Find(Guid id)
    {
        return cache.Get<OpenedList>(KeyOf(id));
    }

    private static string KeyOf(Guid id)
    {
        return $"{nameof(OpenedLists)}__{id}";
    }
}
