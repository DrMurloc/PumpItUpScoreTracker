using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services.Search;

public sealed record SearchElsewhere(
    IReadOnlyList<SearchMixPage> Mixes,
    IReadOnlyList<SearchOtherSong> Songs,
    IReadOnlyList<SearchArtist> SongArtists,
    IReadOnlyList<SearchArtist> StepArtists,
    IReadOnlyDictionary<string, SearchSongHint> OnTheMix)
{
    public static SearchElsewhere From(Elsewhere found, IEnumerable<MixInAList> mixes, IReadOnlyDictionary<Name, Name> koreanNames)
    {
        var withSongs = mixes.Where(mix => mix.Songs > 0).ToArray();
        var places = withSongs.Select((mix, at) => (mix.Mix, at)).ToDictionary(mix => mix.Mix, mix => mix.at);
        var others = found.Songs.Select((song, at) => (Path: song.Song.PagePath(), at)).ToDictionary(song => song.Path, song => song.at);
        return new SearchElsewhere(withSongs.Select(SearchMixPage.From).ToArray(),
            found.Songs.Select(song => new SearchOtherSong(song.Song.Name, KoreanOf(song.Song), song.Artist, song.Song.ImagePath.ToString(),
                AddressOf(song.Song), places[song.LastOn], song.HasANamesake)).ToArray(),
            found.SongArtists.Select(ToFind).ToArray(), found.StepArtists.Select(ToFind).ToArray(),
            found.OnTheMix.Where(song => song.HasANamesake || song.Artist != song.Song.Artist.ToString()).GroupBy(song => ChartSlugs.SlugifySong(song.Song.Name))
                .ToDictionary(row => row.Key, row => new SearchSongHint(row.ToArray())));

        string? KoreanOf(Song song)
        {
            return koreanNames.TryGetValue(song.Name, out var korean) && korean != song.Name ? korean.ToString() : null;
        }

        SearchArtist ToFind(PersonToFind person)
        {
            return new SearchArtist(person.Name, person.Made > 1 ? person.Address.Split('/')[^1] : null, person.Made, person.IsOnTheMix,
                person.KnownAs is [] ? null : person.KnownAs, person.AlsoIn is [] ? null : person.AlsoIn,
                person.Songs.Select(song => others.TryGetValue(song.PagePath(), out var at) ? at : (object)ChartSlugs.SlugifySong(song.Name)).ToArray());
        }
    }

    internal static string AddressOf(Song song)
    {
        return song.PagePath().Split('/')[^1];
    }
}

public sealed record SearchMixPage(string Name, string? Short, string To, int? Year, int Songs, string? Logo)
{
    public static SearchMixPage From(MixInAList mix)
    {
        var (name, inShort) = (mix.Mix.GetName(), mix.Mix.GetShortName());
        return new SearchMixPage(name, inShort == name ? null : inShort, mix.Mix.PagePath(), mix.Year, mix.Songs, mix.Mix.IsPrimary() ? mix.Mix.ToString() : null);
    }
}

public sealed record SearchOtherSong(string Name, string? Korean, string? Artist, string Picture, string Page, int On, bool IsTwin);

public sealed record SearchArtist(
    string Name,
    string? Page,
    int Made,
    bool IsHere,
    IReadOnlyList<string>? KnownAs,
    IReadOnlyList<string>? AlsoIn,
    IReadOnlyList<object> Songs);

public sealed record SearchSongHint(string? Page, string? Artist, bool IsTwin, int? Songs)
{
    public SearchSongHint(IReadOnlyList<SongToFind> ofOneName)
        : this(ofOneName is [{ HasANamesake: true }] ? SearchElsewhere.AddressOf(ofOneName[0].Song) : null,
            ofOneName[0].Artist == ofOneName[0].Song.Artist.ToString() ? null : ofOneName[0].Artist ?? "", ofOneName[0].HasANamesake,
            ofOneName.Count > 1 ? ofOneName.Count : null)
    {
    }
}
