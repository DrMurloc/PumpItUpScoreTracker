using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ScoreTracker.Catalog.Domain;

internal static partial class PiuCenterKeyParser
{
    private static readonly IReadOnlySet<string> RejectedKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Gargoyle_-_FULL_SONG_-_v2_-_Sanxion7_S21_FULLSONG",
            "Baroque_Virus_-_FULL_SONG_-_v2_-_Zircon_D23_INFOBAR_2_FULLSONG"
        };

    public static bool IsRejected(string externalKey)
    {
        return RejectedKeys.Contains(externalKey);
    }

    private static readonly Regex KeyPattern = new(
        @"^(?<body>.*)_(?<sl>[SD]\d+)(?:_INFOBAR(?:_[A-Z0-9]+)*)?_(?<suffix>(?:HALFDOUBLE_)?(?:ARCADE|REMIX|SHORTCUT|FULLSONG))$",
        RegexOptions.Compiled);

    public static bool TryParse(string externalKey, out PiuCenterKeyParts parts)
    {
        var match = KeyPattern.Match(externalKey);
        if (!match.Success)
        {
            parts = default!;
            return false;
        }

        var body = match.Groups["body"].Value;
        var separator = body.LastIndexOf("_-_", StringComparison.Ordinal);
        parts = new PiuCenterKeyParts(
            StripVariantMarker(separator < 0 ? body : body[..separator]),
            separator < 0 ? string.Empty : body[(separator + 3)..],
            match.Groups["sl"].Value,
            match.Groups["suffix"].Value);
        return true;
    }

    private static string StripVariantMarker(string songPart)
    {
        var marker = VariantMarkerPattern().Match(songPart);
        return marker.Success ? songPart[..marker.Index] : songPart;
    }

    [GeneratedRegex(@"_v\d+$", RegexOptions.IgnoreCase)]
    private static partial Regex VariantMarkerPattern();

    public static string StripTrailingParenthetical(string artist)
    {
        var open = artist.LastIndexOf('(');
        return open > 0 && artist.EndsWith(")", StringComparison.Ordinal)
            ? artist[..open].TrimEnd()
            : artist;
    }

    public static string Normalize(string value)
    {
        var folded = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(folded.Length);
        foreach (var ch in folded)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(ch)) builder.Append(char.ToLowerInvariant(ch));
        }

        return builder.ToString();
    }
}

[ExcludeFromCodeCoverage]
internal sealed record PiuCenterKeyParts(string SongPart, string ArtistPart, string SordLevel, string Variant);
