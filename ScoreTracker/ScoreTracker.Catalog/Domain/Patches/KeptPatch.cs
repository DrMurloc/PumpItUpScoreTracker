using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Patches;

[ExcludeFromCodeCoverage]
internal sealed record KeptPatch(string Version, DateOnly? Day, IReadOnlyList<PatchDisagreement> Loose, IReadOnlyList<KeptSong> Songs)
{
    public KeptSong? Find(PatchSongRecord song) => Songs.FirstOrDefault(each => each.Song.IsOfRiseMix == song.IsOfRiseMix && SongKey.Of(each.Song.Name) == SongKey.Of(song.Name));
}

[ExcludeFromCodeCoverage]
internal sealed record KeptSong(int Place, PatchSongRecord Song, bool IsIn)
{
    public KeptState State => IsIn ? KeptState.IsIn : Song.IsReady ? KeptState.Ready : KeptState.Waits;
}

internal enum KeptState
{
    Ready,
    Waits,
    IsIn
}
