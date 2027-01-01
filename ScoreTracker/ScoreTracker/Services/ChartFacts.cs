using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public static class ChartFacts
{
    public static IReadOnlyList<string> Of(Chart chart, IStringLocalizer L)
    {
        return Of(chart, L, words => words, sentence => string.Format(sentence, chart.Song.Artist), sentence => string.Format(sentence, chart.StepArtist));
    }

    public static IReadOnlyList<T> Of<T>(Chart chart, IStringLocalizer L, Func<string, T> plain, Func<string, T> byWhom, Func<string, T> whoseSteps)
    {
        var pieces = new List<T> { plain(L[SongTypeText.Name(chart.Song.Type)]) };
        if (chart.Song.Channel is { } channel) pieces.Add(plain(L[channel.GetLabelKey()]));
        pieces.Add(byWhom(L["song by {0}"]));
        if (chart.StepArtist != null && chart.StepArtist.ToString() != "Unknown") pieces.Add(whoseSteps(L["steps by {0}"]));
        if (chart.Song.Bpm is { } bpm) pieces.Add(plain(L["{0} BPM", BpmText.Of(bpm)]));
        if (chart.NoteCount is > 0) pieces.Add(plain(L["{0} notes", chart.NoteCount.Value.ToString("N0")]));
        return pieces;
    }
}
