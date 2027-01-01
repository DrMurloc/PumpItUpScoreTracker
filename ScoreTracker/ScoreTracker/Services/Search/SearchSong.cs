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
                .ThenBy(c => c.CanonicalPath() != c.PathOnItsMix()).ThenBy(c => c.Id)
                .DistinctBy(c => (c.DifficultyString, ChartSlugs.DifficultySlug(c)))
                .Select(chart => CodeOf(chart, glows.Of(chart.Id)))));
    }

    private static string CodeOf(Chart chart, BubbleGlow glow)
    {
        var ghost = chart.IsGhost ? "~" : "";
        var code = chart.DifficultyString.ToLowerInvariant();
        var address = ChartSlugs.DifficultySlug(chart);
        var rest = $"{(glow == BubbleGlow.None ? "" : glow.ToString().ToLowerInvariant())}:{HomeOf(chart, address)}".TrimEnd(':');
        return ghost + (rest.Length > 0 ? $"{code}:{address}:{rest}" : address == code ? code : $"{code}:{address}");
    }

    private static string HomeOf(Chart chart, string address)
    {
        if (chart.Home == null || chart.Home.Mix == chart.Mix) return "";
        var (mix, difficulty) = (ChartSlugs.MixSlug(chart.Home.Mix), ChartSlugs.DifficultySlug(chart.AtHome()));
        return difficulty == address ? mix : $"{mix}/{difficulty}";
    }
}
