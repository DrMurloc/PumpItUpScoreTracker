using System.Text;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public static class ChartSlugs
{
    private static readonly IReadOnlyDictionary<string, string> UnslugifiableNames =
        new Dictionary<string, string>
        {
            ["!"] = "exclamation"
        };

    public static string SlugifySong(Name songName)
    {
        var raw = songName.ToString();
        var slug = Slugify(raw);
        if (slug.Length > 0) return slug;
        return UnslugifiableNames.TryGetValue(raw, out var named) ? named : "untitled";
    }

    public static string PagePath(this Song song)
    {
        return $"/Songs/{song.Address ?? SlugifySong(song.Name)}";
    }

    public static string MixSlug(MixEnum mix)
    {
        return Slugify(mix.GetName());
    }

    public static string PagePath(this MixEnum mix)
    {
        return $"/Mixes/{MixSlug(mix)}";
    }

    public static string PagePath(this VersionStamp update)
    {
        return $"{update.Mix.PagePath()}/{Uri.EscapeDataString(update.Version)}";
    }

    private static readonly IReadOnlyDictionary<string, MixEnum> MixesBySlug =
        Enum.GetValues<MixEnum>().ToDictionary(MixSlug, m => m);

    public static bool TryParseMixSlug(string? slug, out MixEnum mix)
    {
        if (slug != null && MixesBySlug.TryGetValue(slug.ToLowerInvariant(), out mix)) return true;
        mix = default;
        return false;
    }

    public static string DifficultySlug(Chart chart)
    {
        return Slugify(chart.Slot != null ? chart.DifficultyDisplay : chart.DifficultyString);
    }

    public static string SongPath(this Chart chart)
    {
        return $"/Charts/{MixSlug(chart.Mix)}/{SlugifySong(chart.Song.Name)}";
    }

    public static string PathOnItsMix(this Chart chart)
    {
        return $"{chart.SongPath()}/{DifficultySlug(chart)}";
    }

    public static string CanonicalPath(this Chart chart)
    {
        return chart.AtHome().PathOnItsMix();
    }

    private static string Slugify(string value)
    {
        var builder = new StringBuilder(value.Length);
        var pendingHyphen = false;
        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character))
            {
                if (pendingHyphen && builder.Length > 0) builder.Append('-');
                pendingHyphen = false;
                builder.Append(char.ToLowerInvariant(character));
            }
            else if (char.IsWhiteSpace(character) || character is '-' or '_')
            {
                pendingHyphen = true;
            }
        }

        return builder.ToString();
    }
}
