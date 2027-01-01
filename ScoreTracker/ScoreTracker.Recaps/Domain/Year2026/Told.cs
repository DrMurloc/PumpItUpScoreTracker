using ScoreTracker.Domain.Services;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Told
{
    private static readonly IReadOnlySet<Achievement2026> AboutAFolder = new HashSet<Achievement2026>
        { Achievement2026.Completionist, Achievement2026.YouKnowPumpItUpDoesntDoLampsRight };

    private readonly HashSet<Achievement2026> _achievements = new();
    private readonly HashSet<Name> _artists = new();
    private readonly HashSet<Name> _songs = new();

    public HashSet<Badge2026> Badges { get; } = new();

    public bool HasTheirPlaceInTheWorld { get; set; }

    public bool HasTheirHardestPass { get; set; }

    public bool HasTheirCoOps { get; init; }

    public bool Has(Song song)
    {
        return Has(song.WithoutItsCut());
    }

    public bool Has(Name songWithoutItsCut)
    {
        return _songs.Contains(songWithoutItsCut);
    }

    public bool Has(Achievement2026 achievement)
    {
        return _achievements.Contains(achievement)
            || (AboutAFolder.Contains(achievement) && _achievements.Overlaps(AboutAFolder));
    }

    public bool HasArtist(string artist)
    {
        return Artists.OfSongs.Credited(artist).Any(_artists.Contains);
    }

    public void Add(Song? song)
    {
        if (song != null) _songs.Add(song.WithoutItsCut());
    }

    public void Add(Achievement2026 achievement)
    {
        _achievements.Add(achievement);
    }

    public void AddArtist(string artist)
    {
        _artists.UnionWith(Artists.OfSongs.Credited(artist));
    }
}
