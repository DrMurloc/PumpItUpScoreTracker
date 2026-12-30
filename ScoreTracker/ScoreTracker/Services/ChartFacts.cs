using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public static class ChartFacts
{
    public static IReadOnlyList<string> Of(Chart chart, IStringLocalizer L)
    {
        var pieces = new List<string> { L[SongTypeText.Name(chart.Song.Type)].Value };
        if (chart.Song.Channel is { } channel) pieces.Add(L[channel.GetLabelKey()].Value);
        pieces.Add(L["song by {0}", chart.Song.Artist].Value);
        if (chart.StepArtist != null && chart.StepArtist.ToString() != "Unknown")
            pieces.Add(L["steps by {0}", chart.StepArtist].Value);
        if (chart.Song.Bpm is { } bpm) pieces.Add(L["{0} BPM", BpmText.Of(bpm)].Value);
        if (chart.NoteCount is > 0) pieces.Add(L["{0} notes", chart.NoteCount.Value.ToString("N0")].Value);
        return pieces;
    }
}
