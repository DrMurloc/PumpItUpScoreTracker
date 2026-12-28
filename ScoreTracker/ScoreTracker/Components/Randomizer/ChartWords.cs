using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Randomizer;

public class ChartWords(IStringLocalizer<App> words)
{
    protected IStringLocalizer<App> L { get; } = words;

    public string NameOf(Chart chart)
    {
        return $"{chart.Song.Name} {LevelOf(chart)}";
    }

    public string LevelOf(Chart chart)
    {
        return chart.Type == ChartType.CoOp ? L["Co-op ×{0}", chart.PlayerCount] : chart.DifficultyString;
    }

    public string FactsOf(Song song)
    {
        return string.Join(" · ", new[]
        {
            song.Type == SongType.Arcade ? null : L[SongTypeText.Name(song.Type)].Value,
            song.Bpm is { } bpm ? L["{0} BPM", BpmText.Of(bpm)].Value : null,
            song.Duration > TimeSpan.Zero ? $"{(int)song.Duration.TotalMinutes}:{song.Duration.Seconds:00}" : null
        }.OfType<string>());
    }
}
