using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SongRecord(
    Name Name,
    SongType Type,
    Uri ImagePath,
    TimeSpan Duration,
    Name Artist,
    decimal? MinBpm,
    decimal? MaxBpm,
    Channel? Channel = null)
{
    public static SongRecord From(Song song)
    {
        return new SongRecord(song.Name, song.Type, song.ImagePath, song.Duration, song.Artist,
            song.Bpm?.Min, song.Bpm?.Max, song.Channel);
    }
}
