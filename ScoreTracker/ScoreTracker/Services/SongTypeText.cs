using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class SongTypeText
{
    public static string Name(SongType type)
    {
        return type switch
        {
            SongType.Arcade => "Arcade",
            SongType.ShortCut => "Short Cut",
            SongType.FullSong => "Full Song",
            SongType.Remix => "Remix",
            _ => type.ToString()
        };
    }
}
