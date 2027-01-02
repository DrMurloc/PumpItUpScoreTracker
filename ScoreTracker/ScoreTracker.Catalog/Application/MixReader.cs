using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Mixes;
using ScoreTracker.Catalog.Domain.Songs;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class MixReader(SongReader reader, ChartNameReader names)
{
    public async Task<MixesOnFile> Read(CancellationToken cancellationToken)
    {
        var (catalog, songs) = await reader.Read(cancellationToken);
        return new MixesOnFile(catalog, songs, await names.GetPlaces(CultureInfo.CurrentCulture, cancellationToken));
    }
}

internal sealed class MixesOnFile(ChartCatalog catalog, SongIndex songs, IReadOnlyDictionary<string, int> places)
{
    private const int Pictures = 6;

    public ChartCatalog Catalog => catalog;

    public KnownMixes Known => songs.Known;

    public MixOnFile On(MixEnum mix)
    {
        return new MixOnFile(catalog, songs, mix);
    }

    public MixEnum DebutOf(SongOnFile song)
    {
        return songs.CameWith(song.Id).Mix;
    }

    public IOrderedEnumerable<T> ByName<T>(IEnumerable<T> all, Func<T, Song> songOf)
    {
        return all.OrderBy(each => places[songOf(each).Name]).ThenBy(each => songOf(each).PagePath(), StringComparer.Ordinal);
    }

    public IReadOnlyList<SongWithCharts> Listed(IEnumerable<SongOnFile> some)
    {
        return ByName(some, song => song.Song).Select(song => new SongWithCharts(song.Song, song.Charts) { Credit = songs.CreditOf(song.Id) }).ToArray();
    }

    public UpdateInShort InShort(UpdateOnFile update, bool isTheRelease)
    {
        return new UpdateInShort(update.Name, isTheRelease, update.Songs.Count, update.Charts, ByName(update.Songs.Select(song => song.Song), song => song).Take(Pictures).ToArray());
    }
}
