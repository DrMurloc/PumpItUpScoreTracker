using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public static class PiuCenterAddress
{
    public static string Of(Chart chart, string? bankedKey)
    {
        return $"https://www.piucenter.com/chart/{Uri.EscapeDataString(bankedKey ?? BuiltFrom(chart))}";
    }

    private static string BuiltFrom(Chart chart)
    {
        var suffix = chart.Song.Type switch
        {
            SongType.Remix => "REMIX",
            SongType.ShortCut => "SHORTCUT",
            SongType.FullSong => "FULLSONG",
            _ => "ARCADE"
        };
        return $"{chart.Song.Name}_-_{chart.Song.Artist}_{chart.Type.GetShortHand()}{(int)chart.Level}_{suffix}"
            .Replace(' ', '_');
    }
}
