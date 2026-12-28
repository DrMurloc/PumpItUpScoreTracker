using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services.Search;

public sealed record SearchSong(string Name, string? Korean, string Artist, string Picture, string To, string Charts)
{
    public static IReadOnlyList<SearchSong> From(IEnumerable<Chart> charts, IReadOnlyDictionary<Name, Name> koreanNames, GlowingCharts glows)
    {
        return charts.GroupBy(c => c.Song.Name)
            .OrderBy(song => song.Key.ToString(), StringComparer.OrdinalIgnoreCase)
            .Select(song => From(song.ToArray(), koreanNames, glows))
            .ToArray();
    }

    private static SearchSong From(IReadOnlyList<Chart> charts, IReadOnlyDictionary<Name, Name> koreanNames, GlowingCharts glows)
    {
        var song = charts[0].Song;
        return new SearchSong(song.Name,
            koreanNames.TryGetValue(song.Name, out var korean) && korean != song.Name
                ? korean.ToString()
                : null,
            song.Artist, song.ImagePath.ToString(), charts[0].SongPath(),
            string.Join(' ', charts
                .OrderBy(c => c.Type.Category()).ThenBy(c => c.Type).ThenBy(c => (int)c.Level).ThenBy(c => c.IsGhost)
                .DistinctBy(c => (c.DifficultyString, ChartSlugs.DifficultySlug(c)))
                .Select(chart => CodeOf(chart, glows.Of(chart.Id)))));
    }

    private static string CodeOf(Chart chart, BubbleGlow glow)
    {
        var ghost = chart.IsGhost ? "~" : "";
        var code = chart.DifficultyString.ToLowerInvariant();
        var address = ChartSlugs.DifficultySlug(chart);
        return ghost + (glow != BubbleGlow.None ? $"{code}:{address}:{glow.ToString().ToLowerInvariant()}" : address == code ? code : $"{code}:{address}");
    }
}
