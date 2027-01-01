using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Songs;

public sealed class ArtistLinks(Listed of, Name name, ArtistAddress asked, WayToLook way)
{
    private readonly string _theirs = $"{(of == Listed.SongArtists ? "artist" : "stepArtist")} = {SongFilter.Quoted(name)}";

    public string Everything(string? andThat = null)
    {
        return To(ChartListMixes.All, andThat);
    }

    public string OnTheMix(string? andThat = null)
    {
        return To(null, andThat);
    }

    public string Shown(string? andThat = null)
    {
        return To(way == WayToLook.All ? ChartListMixes.All : asked.Mixes, way == WayToLook.Fits ? $"({asked.Filter})" : null, andThat);
    }

    private string To(IReadOnlyList<MixEnum>? mixes, params string?[] those)
    {
        return (ChartListAddress.Empty with { Mixes = mixes, Filter = string.Join(" and ", those.OfType<string>().Prepend(_theirs)) }).Written;
    }
}
